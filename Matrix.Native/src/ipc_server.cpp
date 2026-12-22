#include "matrix_native/ipc_server.hpp"

#include "matrix_native/hwid_profile.hpp"
#include "matrix_native/ipc_protocol.hpp"
#include "matrix_native/jvm_bridge.hpp"
#include "matrix_native/platform_util.hpp"

#include <bcrypt.h>
#include <sddl.h>

#include <array>
#include <atomic>
#include <chrono>
#include <cstring>
#include <ctime>
#include <format>
#include <mutex>
#include <string>
#include <vector>

namespace matrix_native {

namespace {

struct IpcServerState {
    RuntimeState* runtime = nullptr;
    HANDLE mapping = nullptr;
    HANDLE request_event = nullptr;
    HANDLE response_event = nullptr;
    HANDLE worker = nullptr;
    void* view = nullptr;
    std::array<std::uint8_t, ipc::kSessionKeySize> session_key{};
    std::array<std::uint8_t, 16> session_id{};
    std::atomic<bool> running{false};
};

std::mutex g_ipc_mutex;
IpcServerState g_ipc;

std::int64_t AtomicRead64(volatile LONG64* ptr) noexcept {
    return ::InterlockedCompareExchange64(ptr, 0, 0);
}

std::int64_t AtomicExchange64(volatile LONG64* ptr, std::int64_t value) noexcept {
    return ::InterlockedExchange64(ptr, value);
}

bool RandomBytes(void* buffer, std::size_t size) {
    if (buffer == nullptr || size == 0)
        return false;
    static std::once_flag once;
    static void* system_function = nullptr;
    std::call_once(once, [] {
        HMODULE advapi = ::GetModuleHandleW(L"advapi32.dll");
        if (advapi != nullptr) {
            system_function = reinterpret_cast<void*>(::GetProcAddress(advapi, "SystemFunction036"));
        }
    });
    if (system_function != nullptr) {
        using RtlGenRandomFn = BOOLEAN(WINAPI*)(PVOID, ULONG);
        auto fn = reinterpret_cast<RtlGenRandomFn>(system_function);
        if (fn(buffer, static_cast<ULONG>(size))) {
            return true;
        }
    }
    const NTSTATUS st = ::BCryptGenRandom(nullptr, static_cast<PUCHAR>(buffer), static_cast<ULONG>(size),
                                          BCRYPT_USE_SYSTEM_PREFERRED_RNG);
    return BCRYPT_SUCCESS(st);
}

bool ValidateAuthorization(const HwidProfile& profile, std::string& out_error) {
    if (!profile.authorization.has_value()) {
        return true;
    }
    const AuthorizationToken& tok = *profile.authorization;
    const std::int64_t now = static_cast<std::int64_t>(std::time(nullptr));
    if (!ValidateAuthTimestampWindow(static_cast<std::int64_t>(tok.timestamp_unix), now)) {
        out_error = "authorization timestamp is outside the valid window";
        return false;
    }

    std::string timestamp_text = std::to_string(tok.timestamp_unix);
    {
        const std::size_t first = profile.authorization_raw.find('|');
        if (first != std::string::npos) {
            const std::size_t second = profile.authorization_raw.find('|', first + 1);
            if (second != std::string::npos) {
                timestamp_text = profile.authorization_raw.substr(first + 1, second - first - 1);
            }
        }
    }
    const std::string digest =
        ComputeAuthorizationDigestV1(timestamp_text, tok.nonce, profile.processor_id, profile.system_uuid);
    if (digest != tok.digest_hex) {
        out_error = "authorization digest mismatch";
        return false;
    }
    return true;
}

bool IsReady(const RuntimeState& state) {
    return state.ready.load();
}

bool SendFrame(void* view, const std::array<std::uint8_t, ipc::kSessionKeySize>& key,
               const std::array<std::uint8_t, 16>& session_id, std::int64_t seq, std::uint64_t request_id,
               std::uint32_t operation, std::uint32_t status, std::vector<std::uint8_t>& out_packet) {
    auto* base = static_cast<std::uint8_t*>(view);
    ipc::FrameHeader header{};
    header.seq = static_cast<std::uint64_t>(seq);
    header.request_id = request_id;
    header.operation = operation;
    header.status = status;
    header.payload_len = 0;
    header.reserved = 0;
    std::string error;
    if (!ipc::EncryptCommandFrame(key, session_id, header, nullptr, 0, ipc::kDirectionResponse, out_packet, error)) {
        return false;
    }
    if (out_packet.size() > ipc::kMaxFrameSize)
        return false;
    std::memcpy(base + ipc::kResponseSlotOffset + ipc::kSlotFrameOffset, out_packet.data(), out_packet.size());
    auto* slot = reinterpret_cast<ipc::SlotHeader*>(base + ipc::kResponseSlotOffset);
    slot->frame_size = static_cast<std::uint32_t>(out_packet.size());
    AtomicExchange64(reinterpret_cast<volatile LONG64*>(&slot->write_seq), seq);
    return true;
}

void CloseIpcResources(bool zero_magic) {
    HANDLE mapping = nullptr;
    HANDLE request_event = nullptr;
    HANDLE response_event = nullptr;
    void* view = nullptr;
    {
        std::scoped_lock lock(g_ipc_mutex);
        mapping = g_ipc.mapping;
        request_event = g_ipc.request_event;
        response_event = g_ipc.response_event;
        view = g_ipc.view;
        g_ipc.mapping = nullptr;
        g_ipc.request_event = nullptr;
        g_ipc.response_event = nullptr;
        g_ipc.view = nullptr;
        g_ipc.running = false;
    }
    if (view != nullptr && zero_magic) {
        ::InterlockedExchange(reinterpret_cast<volatile LONG*>(view), 0);
    }
    if (response_event != nullptr) {
        ::SetEvent(response_event);
    }
    if (request_event != nullptr) {
        ::SetEvent(request_event);
    }
    if (view != nullptr) {
        ::UnmapViewOfFile(view);
    }
    ::SecureZeroMemory(g_ipc.session_key.data(), g_ipc.session_key.size());
    ::SecureZeroMemory(g_ipc.session_id.data(), g_ipc.session_id.size());
    if (response_event != nullptr)
        ::CloseHandle(response_event);
    if (request_event != nullptr)
        ::CloseHandle(request_event);
    if (mapping != nullptr)
        ::CloseHandle(mapping);
}

DWORD WINAPI IpcCommandWorker(LPVOID) {
    if (!g_ipc.running.load() || g_ipc.view == nullptr) {
        return 0;
    }
    RuntimeState* state = g_ipc.runtime;
    auto* base = static_cast<std::uint8_t*>(g_ipc.view);
    auto* channel = reinterpret_cast<ipc::ChannelHeader*>(base);
    auto* request_slot = reinterpret_cast<ipc::SlotHeader*>(base + ipc::kRequestSlotOffset);
    auto* response_slot = reinterpret_cast<ipc::SlotHeader*>(base + ipc::kResponseSlotOffset);
    auto* request_data = base + ipc::kRequestSlotOffset + ipc::kSlotFrameOffset;

    std::int64_t response_seq = 0;
    std::int64_t last_request_seq = 0;
    bool ready_notification_sent = false;
    bool failed = false;
    std::vector<std::uint8_t> packet;
    std::vector<std::uint8_t> response_packet;

    while (g_ipc.running.load() && !failed) {
        const std::int64_t client_ack = AtomicRead64(reinterpret_cast<volatile LONG64*>(&response_slot->read_seq));
        if (client_ack < 0 || client_ack > response_seq || (response_seq > 0 && client_ack < response_seq - 1)) {
            state->logger.WriteLine("WARN", "IPC worker exception; closing session");
            failed = true;
            break;
        }
        if (client_ack != response_seq) {
            const DWORD wait = ::WaitForSingleObject(g_ipc.request_event, 100);
            if (wait == WAIT_FAILED) {
                failed = true;
                break;
            }
            continue;
        }
        if (::InterlockedCompareExchange(reinterpret_cast<volatile LONG*>(&channel->magic), 0, 0) !=
            static_cast<LONG>(ipc::kChannelMagic)) {
            failed = true;
            break;
        }

        if (!ready_notification_sent && IsReady(*state)) {
            const std::int64_t next_seq = response_seq + 1;
            if (!SendFrame(g_ipc.view, g_ipc.session_key, g_ipc.session_id, next_seq, 0, 0, 0, response_packet)) {
                failed = true;
                break;
            }
            response_seq = next_seq;
            ready_notification_sent = true;
            ::SetEvent(g_ipc.response_event);
            state->logger.WriteLine("INFO", "IPC initialization complete; operations ready");
            continue;
        }

        const std::int64_t req_read = AtomicRead64(reinterpret_cast<volatile LONG64*>(&request_slot->read_seq));
        if (req_read != last_request_seq) {
            state->logger.WriteLine("WARN", "IPC worker exception; closing session");
            failed = true;
            break;
        }
        const std::int64_t req_seq = AtomicRead64(reinterpret_cast<volatile LONG64*>(&request_slot->write_seq));
        if (req_seq == last_request_seq) {
            const DWORD wait = ::WaitForSingleObject(g_ipc.request_event, 100);
            if (wait == WAIT_FAILED) {
                failed = true;
                break;
            }
            continue;
        }
        if (req_seq <= 0 || req_seq <= last_request_seq) {
            state->logger.WriteLine("WARN", "IPC worker exception; closing session");
            failed = true;
            break;
        }
        const std::uint32_t frame_size = request_slot->frame_size;
        if (frame_size < ipc::kFrameOverhead || frame_size > ipc::kMaxFrameSize) {
            state->logger.WriteLine("WARN", "IPC worker exception; closing session");
            failed = true;
            break;
        }
        std::vector<std::uint8_t> frame(frame_size);
        std::memcpy(frame.data(), request_data, frame_size);
        if (frame.size() < sizeof(ipc::FrameHeader)) {
            failed = true;
            break;
        }
        ipc::FrameHeader outer{};
        std::memcpy(&outer, frame.data(), sizeof(outer));
        if (static_cast<std::int64_t>(outer.seq) != req_seq || static_cast<std::int64_t>(outer.request_id) != req_seq) {
            state->logger.WriteLine("WARN", "IPC worker exception; closing session");
            failed = true;
            break;
        }
        ipc::FrameHeader header{};
        std::vector<std::uint8_t> payload;
        std::string error;
        if (!ipc::DecryptCommandFrame(g_ipc.session_key, g_ipc.session_id, frame.data(), frame.size(),
                                      ipc::kDirectionRequest, header, payload, error) ||
            !ipc::ValidateCommandFrame(header, frame_size, error) || static_cast<std::int64_t>(header.seq) != req_seq ||
            static_cast<std::int64_t>(header.request_id) != req_seq) {
            state->logger.WriteLine("WARN", "IPC authentication failed; command discarded; closing session");
            failed = true;
            break;
        }

        std::uint32_t status = static_cast<std::uint32_t>(ipc::Status::Ok);
        switch (static_cast<ipc::Operation>(header.operation)) {
        case ipc::Operation::WaitReady:
            status = IsReady(*state) ? static_cast<std::uint32_t>(ipc::Status::Ok)
                                     : static_cast<std::uint32_t>(ipc::Status::NotReady);
            break;
        case ipc::Operation::Accept: {
            if (payload.size() > ipc::kMaxAcceptBytes || (payload.size() & 1u) != 0) {
                status = static_cast<std::uint32_t>(ipc::Status::InvalidRequest);
            } else {
                const auto* units = reinterpret_cast<const std::uint16_t*>(payload.data());
                status = ExecuteSyncTokenOperation(*state, false, units, payload.size() / 2);
            }
            break;
        }
        case ipc::Operation::Logout:
            if (header.payload_len != 0) {
                status = static_cast<std::uint32_t>(ipc::Status::InvalidRequest);
            } else {
                status = ExecuteSyncTokenOperation(*state, true, nullptr, 0);
            }
            break;
        case ipc::Operation::UpdateHwidProfile:
            if (header.payload_len == 0) {
                status = static_cast<std::uint32_t>(ipc::Status::InvalidRequest);
            } else {
                status = static_cast<std::uint32_t>(ipc::Status::Ok);
                state->logger.WriteLine("INFO", "IPC HWID profile ignored; bootstrap profile already consumed");
            }
            break;
        default:
            status = static_cast<std::uint32_t>(ipc::Status::InvalidRequest);
            break;
        }

        if (!payload.empty()) {
            ::SecureZeroMemory(payload.data(), payload.size());
        }
        AtomicExchange64(reinterpret_cast<volatile LONG64*>(&request_slot->read_seq), req_seq);
        last_request_seq = req_seq;

        const std::int64_t next_response_seq = response_seq + 1;
        if (!SendFrame(g_ipc.view, g_ipc.session_key, g_ipc.session_id, next_response_seq, header.request_id,
                       header.operation, status, response_packet)) {
            failed = true;
            break;
        }
        response_seq = next_response_seq;
        state->logger.WriteLine("INFO", std::format("IPC command operation={} request={} status={}", header.operation,
                                                    header.request_id, status));
        ::SetEvent(g_ipc.response_event);
    }

    if (failed && g_ipc.running.load()) {
        state->logger.WriteLine("WARN", "IPC authentication failed; command discarded; closing session");
    }
    CloseIpcResources(true);
    return 0;
}

}

bool InitializeProfileFromBootstrap(RuntimeState& state) {
    const DWORD pid = ::GetCurrentProcessId();
    const std::wstring name = std::format(L"Local\\MatrixNative.Bootstrap.{}", pid);
    ipc::SharedMemoryView mapping;
    if (!mapping.OpenExisting(name.c_str(), ipc::kBootstrapMapSize, true)) {
        state.logger.WriteLine("WARN", std::format("IPC bootstrap mapping open failed error={}", ::GetLastError()));
        return false;
    }
    auto* header = static_cast<ipc::BootstrapHeader*>(mapping.Data());
    if (header->ready_flag == 0) {
        state.logger.WriteLine("WARN", "IPC bootstrap state is not ready");
        return false;
    }
    if (header->magic != ipc::kBootstrapMagic || header->version != ipc::kBootstrapVersion ||
        header->payload_len == 0 || header->payload_len > ipc::kBootstrapMaxBytes) {
        state.logger.WriteLine("WARN", "IPC bootstrap header is invalid");
        return false;
    }
    const std::size_t payload_len = header->payload_len;
    const auto* payload_bytes = static_cast<const std::uint8_t*>(mapping.Data()) + sizeof(ipc::BootstrapHeader);
    std::string envelope(reinterpret_cast<const char*>(payload_bytes), payload_len);
    ::SecureZeroMemory(mapping.Data(), ipc::kBootstrapMapSize);
    mapping.Close();

    std::string plaintext;
    std::string error;
    if (!VerifyAndDecodeProfileEnvelopeV1(envelope, plaintext, error)) {
        state.logger.WriteLine("WARN", "IPC bootstrap profile rejected: " + error);
        state.logger.WriteLine("WARN", "IPC bootstrap profile failed");
        return false;
    }
    HwidProfile profile;
    if (!profile.LoadFromJson(plaintext, error)) {
        state.logger.WriteLine("WARN", "IPC bootstrap profile rejected: " + error);
        state.logger.WriteLine("WARN", "IPC bootstrap profile failed");
        return false;
    }
    if (!ValidateAuthorization(profile, error)) {
        state.logger.WriteLine("WARN", "IPC bootstrap profile rejected: " + error);
        state.logger.WriteLine("WARN", "IPC bootstrap profile failed");
        return false;
    }
    state.profile = std::move(profile);
    state.profile_loaded = true;
    state.logger.WriteLine("INFO", "IPC bootstrap profile consumed");
    return true;
}

bool StartIpcServer(RuntimeState& state) {
    std::scoped_lock lock(g_ipc_mutex);
    if (g_ipc.running.load())
        return true;

    const DWORD pid = ::GetCurrentProcessId();
    const std::wstring sid = GetCurrentUserSidString();
    if (sid.empty()) {
        state.logger.WriteLine("ERROR", "IPC mapping creation failed error=no-user-sid");
        return false;
    }
    const std::wstring sddl = ipc::BuildRestrictedSddl(sid);
    PSECURITY_DESCRIPTOR sd = nullptr;
    if (!::ConvertStringSecurityDescriptorToSecurityDescriptorW(sddl.c_str(), SDDL_REVISION_1, &sd, nullptr)) {
        state.logger.WriteLine("ERROR", std::format("IPC mapping creation failed error={}", ::GetLastError()));
        return false;
    }
    SECURITY_ATTRIBUTES sa{};
    sa.nLength = sizeof(sa);
    sa.lpSecurityDescriptor = sd;
    sa.bInheritHandle = FALSE;

    const std::wstring mapping_name = std::format(L"Local\\MatrixNative.{}", pid);
    ::SetLastError(0);
    HANDLE mapping = ::CreateFileMappingW(INVALID_HANDLE_VALUE, &sa, PAGE_READWRITE, 0,
                                          static_cast<DWORD>(ipc::kChannelMapSize), mapping_name.c_str());
    const DWORD mapping_err = ::GetLastError();
    ::LocalFree(sd);
    if (mapping == nullptr || mapping_err == ERROR_ALREADY_EXISTS) {
        if (mapping != nullptr)
            ::CloseHandle(mapping);
        state.logger.WriteLine("ERROR", std::format("IPC mapping creation failed error={}",
                                                    mapping_err != 0 ? mapping_err : ::GetLastError()));
        return false;
    }

    const std::wstring request_name = std::format(L"Local\\Microsoft.Windows.Graphics.Dxgi.SurfacePool.{}", pid);
    const std::wstring response_name = std::format(L"Local\\Microsoft.Windows.DirectWrite.GlyphCache.{}", pid);
    ::SetLastError(0);
    HANDLE request_event = ::CreateEventW(nullptr, FALSE, FALSE, request_name.c_str());
    const DWORD req_err = ::GetLastError();
    ::SetLastError(0);
    HANDLE response_event = ::CreateEventW(nullptr, FALSE, FALSE, response_name.c_str());
    const DWORD resp_err = ::GetLastError();
    if (request_event == nullptr || response_event == nullptr || req_err == ERROR_ALREADY_EXISTS ||
        resp_err == ERROR_ALREADY_EXISTS) {
        if (response_event != nullptr)
            ::CloseHandle(response_event);
        if (request_event != nullptr)
            ::CloseHandle(request_event);
        ::CloseHandle(mapping);
        state.logger.WriteLine("ERROR", std::format("IPC event creation failed error={}/{}", req_err, resp_err));
        return false;
    }

    void* view = ::MapViewOfFile(mapping, FILE_MAP_ALL_ACCESS, 0, 0, ipc::kChannelMapSize);
    if (view == nullptr) {
        ::CloseHandle(response_event);
        ::CloseHandle(request_event);
        ::CloseHandle(mapping);
        state.logger.WriteLine("ERROR", std::format("IPC mapping view failed error={}", ::GetLastError()));
        return false;
    }
    ::SecureZeroMemory(view, ipc::kChannelMapSize);

    std::array<std::uint8_t, 16> session_id{};
    std::array<std::uint8_t, ipc::kSessionKeySize> session_key{};
    if (!RandomBytes(session_id.data(), session_id.size()) || !RandomBytes(session_key.data(), session_key.size())) {
        ::UnmapViewOfFile(view);
        ::CloseHandle(response_event);
        ::CloseHandle(request_event);
        ::CloseHandle(mapping);
        state.logger.WriteLine("ERROR", "session crypto initialize failed: SystemFunction036 returned false");
        return false;
    }
    const auto protected_key = ipc::XorTransformSessionKey(session_key, session_id);

    auto* base = static_cast<std::uint8_t*>(view);
    auto* channel = reinterpret_cast<ipc::ChannelHeader*>(base);
    channel->version = ipc::kChannelVersion;
    channel->mapping_size = static_cast<std::uint32_t>(ipc::kChannelMapSize);
    channel->protected_key_size = static_cast<std::uint32_t>(protected_key.size());
    std::memcpy(channel->session_id, session_id.data(), session_id.size());
    std::memcpy(channel->protected_key, protected_key.data(), protected_key.size());
    channel->owner_pid = 0;
    channel->nonce_counter = 0;
    ::InterlockedExchange(reinterpret_cast<volatile LONG*>(base), static_cast<LONG>(ipc::kChannelMagic));

    g_ipc.runtime = &state;
    g_ipc.mapping = mapping;
    g_ipc.request_event = request_event;
    g_ipc.response_event = response_event;
    g_ipc.view = view;
    g_ipc.session_key = session_key;
    g_ipc.session_id = session_id;
    g_ipc.running = true;

    HANDLE worker = ::CreateThread(nullptr, 0, &IpcCommandWorker, nullptr, 0, nullptr);
    if (worker == nullptr) {
        g_ipc.running = false;
        g_ipc.runtime = nullptr;
        ::InterlockedExchange(reinterpret_cast<volatile LONG*>(base), 0);
        ::UnmapViewOfFile(view);
        ::CloseHandle(response_event);
        ::CloseHandle(request_event);
        ::CloseHandle(mapping);
        g_ipc.mapping = nullptr;
        g_ipc.request_event = nullptr;
        g_ipc.response_event = nullptr;
        g_ipc.view = nullptr;
        state.logger.WriteLine("ERROR", "IPC worker thread creation failed");
        return false;
    }
    g_ipc.worker = worker;
    state.ipc_ready = true;
    state.logger.WriteLine("INFO", std::format("IPC listening pid={}", pid));
    return true;
}

void StopIpcServer(RuntimeState& state) {
    HANDLE worker = nullptr;
    {
        std::scoped_lock lock(g_ipc_mutex);
        g_ipc.running = false;
        worker = g_ipc.worker;
        g_ipc.worker = nullptr;
        if (g_ipc.view != nullptr) {
            ::InterlockedExchange(reinterpret_cast<volatile LONG*>(g_ipc.view), 0);
        }
        if (g_ipc.request_event != nullptr)
            ::SetEvent(g_ipc.request_event);
    }
    if (worker != nullptr) {
        (void)::WaitForSingleObject(worker, 3000);
        ::CloseHandle(worker);
    }
    CloseIpcResources(true);
    state.ipc_ready = false;
    state.ready = false;
}

}
