#include "matrix_native/ipc_protocol.hpp"

#include <windows.h>

#include <bcrypt.h>

#include <cstring>
#include <format>
#include <utility>

namespace matrix_native::ipc {

namespace {

struct BcryptAlgHandle {
    BCRYPT_ALG_HANDLE h = nullptr;
    BcryptAlgHandle() = default;
    BcryptAlgHandle(const BcryptAlgHandle&) = delete;
    BcryptAlgHandle& operator=(const BcryptAlgHandle&) = delete;
    ~BcryptAlgHandle() {
        if (h != nullptr) {
            ::BCryptCloseAlgorithmProvider(h, 0);
        }
    }
};

struct BcryptKeyHandle {
    BCRYPT_KEY_HANDLE h = nullptr;
    BcryptKeyHandle() = default;
    BcryptKeyHandle(const BcryptKeyHandle&) = delete;
    BcryptKeyHandle& operator=(const BcryptKeyHandle&) = delete;
    ~BcryptKeyHandle() {
        if (h != nullptr) {
            ::BCryptDestroyKey(h);
        }
    }
};

bool OpenAesGcmKey(const std::array<std::uint8_t, kSessionKeySize>& session_key, BcryptAlgHandle& alg,
                   BcryptKeyHandle& key, std::string& out_error) {
    NTSTATUS st = ::BCryptOpenAlgorithmProvider(&alg.h, BCRYPT_AES_ALGORITHM, nullptr, 0);
    if (!BCRYPT_SUCCESS(st)) {
        out_error = "BCryptOpenAlgorithmProvider(AES) failed";
        return false;
    }
    st = ::BCryptSetProperty(alg.h, BCRYPT_CHAINING_MODE,
                             reinterpret_cast<PUCHAR>(const_cast<wchar_t*>(BCRYPT_CHAIN_MODE_GCM)),
                             static_cast<ULONG>(sizeof(BCRYPT_CHAIN_MODE_GCM)), 0);
    if (!BCRYPT_SUCCESS(st)) {
        out_error = "BCryptSetProperty(GCM) failed";
        return false;
    }
    st = ::BCryptGenerateSymmetricKey(alg.h, &key.h, nullptr, 0, const_cast<PUCHAR>(session_key.data()),
                                      static_cast<ULONG>(session_key.size()), 0);
    if (!BCRYPT_SUCCESS(st)) {
        out_error = "BCryptGenerateSymmetricKey(AES-256) failed";
        return false;
    }
    return true;
}

}

bool EncryptCommandFrame(const std::array<std::uint8_t, kSessionKeySize>& session_key,
                         const std::array<std::uint8_t, 16>& session_id, const FrameHeader& header,
                         const std::uint8_t* payload, std::size_t payload_len, std::uint32_t direction,
                         std::vector<std::uint8_t>& out_packet, std::string& out_error) {
    out_packet.clear();
    if (payload_len > kMaxFrameSize - kFrameOverhead) {
        out_error = "payload exceeds max frame size";
        return false;
    }
    if (payload_len > 0 && payload == nullptr) {
        out_error = "null payload with non-zero length";
        return false;
    }
    if (header.payload_len != payload_len) {
        out_error = "header.payload_len mismatch";
        return false;
    }

    BcryptAlgHandle alg;
    BcryptKeyHandle key;
    if (!OpenAesGcmKey(session_key, alg, key, out_error)) {
        return false;
    }

    auto iv = BuildGcmIv(direction, header.seq);
    auto aad = BuildGcmAad(header, session_id, direction);
    out_packet.resize(sizeof(FrameHeader) + payload_len + kAuthTagSize);
    std::memcpy(out_packet.data(), &header, sizeof(FrameHeader));

    BCRYPT_AUTHENTICATED_CIPHER_MODE_INFO auth_info;
    BCRYPT_INIT_AUTH_MODE_INFO(auth_info);
    auth_info.pbNonce = iv.data();
    auth_info.cbNonce = static_cast<ULONG>(iv.size());
    auth_info.pbAuthData = aad.data();
    auth_info.cbAuthData = static_cast<ULONG>(aad.size());
    auth_info.pbTag = out_packet.data() + sizeof(FrameHeader) + payload_len;
    auth_info.cbTag = static_cast<ULONG>(kAuthTagSize);

    ULONG bytes_written = 0;
    const NTSTATUS st =
        ::BCryptEncrypt(key.h, const_cast<PUCHAR>(payload), static_cast<ULONG>(payload_len), &auth_info, nullptr, 0,
                        out_packet.data() + sizeof(FrameHeader), static_cast<ULONG>(payload_len), &bytes_written, 0);
    if (!BCRYPT_SUCCESS(st) || bytes_written != payload_len) {
        out_packet.clear();
        out_error = "BCryptEncrypt(AES-256-GCM) failed";
        return false;
    }
    return true;
}

bool DecryptCommandFrame(const std::array<std::uint8_t, kSessionKeySize>& session_key,
                         const std::array<std::uint8_t, 16>& session_id, const std::uint8_t* packet,
                         std::size_t packet_len, std::uint32_t direction, FrameHeader& out_header,
                         std::vector<std::uint8_t>& out_payload, std::string& out_error) {
    out_header = {};
    out_payload.clear();
    if (packet == nullptr || packet_len < kFrameOverhead || packet_len > kMaxFrameSize) {
        out_error = "packet length outside [48, 32768]";
        return false;
    }

    FrameHeader hdr{};
    std::memcpy(&hdr, packet, sizeof(FrameHeader));
    const std::size_t payload_len = packet_len - kFrameOverhead;
    if (hdr.payload_len != payload_len) {
        out_error = "header.payload_len does not match packet size";
        return false;
    }

    BcryptAlgHandle alg;
    BcryptKeyHandle key;
    if (!OpenAesGcmKey(session_key, alg, key, out_error)) {
        return false;
    }

    auto iv = BuildGcmIv(direction, hdr.seq);
    auto aad = BuildGcmAad(hdr, session_id, direction);
    std::vector<std::uint8_t> plain(payload_len);

    BCRYPT_AUTHENTICATED_CIPHER_MODE_INFO auth_info;
    BCRYPT_INIT_AUTH_MODE_INFO(auth_info);
    auth_info.pbNonce = iv.data();
    auth_info.cbNonce = static_cast<ULONG>(iv.size());
    auth_info.pbAuthData = aad.data();
    auth_info.cbAuthData = static_cast<ULONG>(aad.size());
    auth_info.pbTag = const_cast<PUCHAR>(packet + sizeof(FrameHeader) + payload_len);
    auth_info.cbTag = static_cast<ULONG>(kAuthTagSize);

    ULONG bytes_written = 0;
    const NTSTATUS st =
        ::BCryptDecrypt(key.h, const_cast<PUCHAR>(packet + sizeof(FrameHeader)), static_cast<ULONG>(payload_len),
                        &auth_info, nullptr, 0, plain.data(), static_cast<ULONG>(payload_len), &bytes_written, 0);
    if (!BCRYPT_SUCCESS(st) || bytes_written != payload_len) {
        if (!plain.empty()) {
            ::SecureZeroMemory(plain.data(), plain.size());
        }
        out_error = "BCryptDecrypt(AES-256-GCM) authentication failed";
        return false;
    }

    out_header = hdr;
    out_payload = std::move(plain);
    return true;
}

std::array<std::uint8_t, kGcmIvSize> BuildGcmIv(std::uint32_t direction, std::uint64_t seq) noexcept {
    std::array<std::uint8_t, kGcmIvSize> iv{};
    std::memcpy(iv.data(), &direction, sizeof(direction));
    std::memcpy(iv.data() + sizeof(direction), &seq, sizeof(seq));
    return iv;
}

std::array<std::uint8_t, kGcmAadSize> BuildGcmAad(const FrameHeader& header,
                                                  const std::array<std::uint8_t, 16>& session_id,
                                                  std::uint32_t direction) noexcept {
    std::array<std::uint8_t, kGcmAadSize> aad{};
    std::memcpy(aad.data(), &header, sizeof(header));
    std::memcpy(aad.data() + sizeof(header), session_id.data(), session_id.size());
    std::memcpy(aad.data() + sizeof(header) + session_id.size(), &direction, sizeof(direction));
    return aad;
}

SharedMemoryView::~SharedMemoryView() {
    Close();
}

SharedMemoryView::SharedMemoryView(SharedMemoryView&& other) noexcept
    : handle_(std::exchange(other.handle_, nullptr)), view_(std::exchange(other.view_, nullptr)),
      size_(std::exchange(other.size_, 0)) {
}

SharedMemoryView& SharedMemoryView::operator=(SharedMemoryView&& other) noexcept {
    if (this != &other) {
        Close();
        handle_ = std::exchange(other.handle_, nullptr);
        view_ = std::exchange(other.view_, nullptr);
        size_ = std::exchange(other.size_, 0);
    }
    return *this;
}

bool SharedMemoryView::OpenExisting(const wchar_t* name, std::size_t min_size, bool writable) {
    Close();
    if (name == nullptr || min_size == 0) {
        return false;
    }
    const DWORD access = writable ? FILE_MAP_ALL_ACCESS : FILE_MAP_READ;
    HANDLE h = ::OpenFileMappingW(access, FALSE, name);
    if (h == nullptr) {
        return false;
    }
    void* ptr = ::MapViewOfFile(h, access, 0, 0, min_size);
    if (ptr == nullptr) {
        ::CloseHandle(h);
        return false;
    }
    handle_ = h;
    view_ = ptr;
    size_ = min_size;
    return true;
}

void SharedMemoryView::Close() noexcept {
    if (view_ != nullptr) {
        ::UnmapViewOfFile(view_);
        view_ = nullptr;
    }
    if (handle_ != nullptr) {
        ::CloseHandle(static_cast<HANDLE>(handle_));
        handle_ = nullptr;
    }
    size_ = 0;
}

std::wstring BuildRestrictedSddl(std::wstring_view user_sid) {
    std::wstring sddl;
    sddl.reserve(std::char_traits<wchar_t>::length(kChannelSddlPrefix) + user_sid.size() + 1);
    sddl.append(kChannelSddlPrefix);
    sddl.append(user_sid);
    sddl.append(kChannelSddlSuffix);
    return sddl;
}

bool ValidateCommandFrame(const FrameHeader& header, std::uint32_t frame_size, std::string& out_error) {
    if (frame_size < kFrameOverhead || frame_size > kMaxFrameSize) {
        out_error = "frame_size outside [48, 32768]";
        return false;
    }
    if (header.status != 0 || header.reserved != 0) {
        out_error = "command frame status/reserved must be zero";
        return false;
    }
    if (header.payload_len > kMaxFrameSize - kFrameOverhead ||
        static_cast<std::size_t>(header.payload_len) + kFrameOverhead != frame_size) {
        out_error = "payload_len + 48 does not match frame_size";
        return false;
    }

    switch (static_cast<Operation>(header.operation)) {
    case Operation::WaitReady:
    case Operation::Logout:
        if (header.payload_len != 0) {
            out_error = "WaitReady/Logout require empty payload";
            return false;
        }
        return true;
    case Operation::Accept:
        if (header.payload_len > kMaxAcceptBytes || (header.payload_len & 1u) != 0u) {
            out_error = "Accept requires even UTF-16LE payload <= 16384 bytes";
            return false;
        }
        return true;
    case Operation::UpdateHwidProfile:
        if (header.payload_len == 0) {
            out_error = "UpdateHwidProfile requires non-empty payload";
            return false;
        }
        return true;
    default:
        out_error = "unknown IPC operation";
        return false;
    }
}

bool ReadBootstrapPayload(std::uint32_t pid, std::vector<std::uint8_t>& out_payload) {
    out_payload.clear();
    const std::wstring name = std::format(L"Local\\MatrixNative.Bootstrap.{}", pid);

    SharedMemoryView mapping;
    if (!mapping.OpenExisting(name.c_str(), kBootstrapMapSize, false)) {
        return false;
    }

    const auto* header = static_cast<const BootstrapHeader*>(mapping.Data());
    if (header->ready_flag == 0 || header->magic != kBootstrapMagic || header->version != kBootstrapVersion ||
        header->payload_len == 0 || header->payload_len > kBootstrapMaxBytes) {
        return false;
    }

    const auto* payload_bytes = static_cast<const std::uint8_t*>(mapping.Data()) + sizeof(BootstrapHeader);
    out_payload.assign(payload_bytes, payload_bytes + header->payload_len);
    return true;
}

}
