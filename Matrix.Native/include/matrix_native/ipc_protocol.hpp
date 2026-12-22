#pragma once

#include <array>
#include <cstddef>
#include <cstdint>
#include <string>
#include <string_view>
#include <vector>

namespace matrix_native::ipc {

inline constexpr wchar_t kBootstrapMappingFmt[] = L"Local\\MatrixNative.Bootstrap.%lu";
inline constexpr wchar_t kChannelMappingFmt[] = L"Local\\MatrixNative.%lu";

inline constexpr wchar_t kRequestEventFmt[] = L"Local\\Microsoft.Windows.Graphics.Dxgi.SurfacePool.%lu";
inline constexpr wchar_t kResponseEventFmt[] = L"Local\\Microsoft.Windows.DirectWrite.GlyphCache.%lu";
inline constexpr wchar_t kChannelSddlPrefix[] = L"D:P(A;;GA;;;SY)(A;;GA;;;";
inline constexpr wchar_t kChannelSddlSuffix[] = L")";

inline constexpr std::uint32_t kBootstrapMagic = 0x42504C43u;
inline constexpr std::uint32_t kBootstrapVersion = 1u;
inline constexpr std::size_t kBootstrapMaxBytes = 32768u;
inline constexpr std::size_t kBootstrapMapSize = 32784u;

inline constexpr std::uint32_t kChannelMagic = 0x50494C43u;
inline constexpr std::uint32_t kChannelVersion = 2u;
inline constexpr std::size_t kChannelMapSize = 69760u;
inline constexpr std::size_t kRequestSlotOffset = 4096u;
inline constexpr std::size_t kResponseSlotOffset = 36928u;
inline constexpr std::size_t kSlotFrameOffset = 64u;
inline constexpr std::size_t kAuthTagSize = 16u;
inline constexpr std::size_t kFrameOverhead = 48u;
inline constexpr std::size_t kMaxFrameSize = 32768u;
inline constexpr std::size_t kMaxAcceptBytes = 16384u;
inline constexpr std::size_t kMaxProtectedKey = 1024u;

enum class Operation : std::uint32_t {
    WaitReady = 1,
    Accept = 2,
    Logout = 3,
    UpdateHwidProfile = 4,
};

enum class Status : std::uint32_t {
    Ok = 0,
    NotReady = 1,
    InvalidRequest = 2,
    JavaException = 3,
    InvalidHwidProfile = 4,
};

struct BootstrapHeader {
    std::int32_t ready_flag;
    std::uint32_t magic;
    std::uint32_t version;
    std::uint32_t payload_len;
};
static_assert(sizeof(BootstrapHeader) == 16);

struct ChannelHeader {
    std::uint32_t magic;
    std::uint32_t version;
    std::uint32_t mapping_size;
    std::uint32_t protected_key_size;
    std::uint8_t session_id[16];
    std::uint8_t protected_key[1024];
    std::int64_t owner_pid;
    std::int64_t nonce_counter;
};
static_assert(offsetof(ChannelHeader, session_id) == 16);
static_assert(offsetof(ChannelHeader, protected_key) == 32);
static_assert(offsetof(ChannelHeader, owner_pid) == 1056);
static_assert(offsetof(ChannelHeader, nonce_counter) == 1064);

struct SlotHeader {
    std::int64_t write_seq;
    std::int64_t read_seq;
    std::uint32_t frame_size;
};
static_assert(offsetof(SlotHeader, frame_size) == 16);

struct FrameHeader {
    std::uint64_t seq;
    std::uint64_t request_id;
    std::uint32_t operation;
    std::uint32_t status;
    std::uint32_t payload_len;
    std::uint32_t reserved;
};
static_assert(sizeof(FrameHeader) == 32);

constexpr std::array<std::uint8_t, 32> XorTransformSessionKey(const std::array<std::uint8_t, 32>& input,
                                                              const std::array<std::uint8_t, 16>& session_id) noexcept {
    std::array<std::uint8_t, 32> out{};
    for (std::size_t i = 0; i < out.size(); ++i) {
        const auto mask = static_cast<std::uint8_t>(167u + i * 61u);
        out[i] = static_cast<std::uint8_t>(static_cast<unsigned>(input[i]) ^
                                           static_cast<unsigned>(session_id[i % session_id.size()]) ^
                                           static_cast<unsigned>(mask));
    }
    return out;
}

[[nodiscard]] std::wstring BuildRestrictedSddl(std::wstring_view user_sid);

[[nodiscard]] bool ValidateCommandFrame(const FrameHeader& header, std::uint32_t frame_size, std::string& out_error);

inline constexpr std::size_t kSessionKeySize = 32u;
inline constexpr std::size_t kGcmIvSize = 12u;
inline constexpr std::size_t kGcmAadSize = 52u;
inline constexpr std::uint32_t kDirectionRequest = 1u;
inline constexpr std::uint32_t kDirectionResponse = 2u;

[[nodiscard]] std::array<std::uint8_t, kGcmIvSize> BuildGcmIv(std::uint32_t direction, std::uint64_t seq) noexcept;

[[nodiscard]] std::array<std::uint8_t, kGcmAadSize> BuildGcmAad(const FrameHeader& header,
                                                                const std::array<std::uint8_t, 16>& session_id,
                                                                std::uint32_t direction) noexcept;

[[nodiscard]] bool EncryptCommandFrame(const std::array<std::uint8_t, kSessionKeySize>& session_key,
                                       const std::array<std::uint8_t, 16>& session_id, const FrameHeader& header,
                                       const std::uint8_t* payload, std::size_t payload_len, std::uint32_t direction,
                                       std::vector<std::uint8_t>& out_packet, std::string& out_error);

[[nodiscard]] bool DecryptCommandFrame(const std::array<std::uint8_t, kSessionKeySize>& session_key,
                                       const std::array<std::uint8_t, 16>& session_id, const std::uint8_t* packet,
                                       std::size_t packet_len, std::uint32_t direction, FrameHeader& out_header,
                                       std::vector<std::uint8_t>& out_payload, std::string& out_error);

class SharedMemoryView {
  public:
    SharedMemoryView() = default;
    ~SharedMemoryView();

    SharedMemoryView(const SharedMemoryView&) = delete;
    SharedMemoryView& operator=(const SharedMemoryView&) = delete;
    SharedMemoryView(SharedMemoryView&& other) noexcept;
    SharedMemoryView& operator=(SharedMemoryView&& other) noexcept;

    [[nodiscard]] bool OpenExisting(const wchar_t* name, std::size_t min_size, bool writable);
    void Close() noexcept;

    [[nodiscard]] void* Data() const noexcept {
        return view_;
    }
    [[nodiscard]] std::size_t Size() const noexcept {
        return size_;
    }
    [[nodiscard]] bool IsOpen() const noexcept {
        return view_ != nullptr;
    }

  private:
    void* handle_ = nullptr;
    void* view_ = nullptr;
    std::size_t size_ = 0;
};

[[nodiscard]] bool ReadBootstrapPayload(std::uint32_t pid, std::vector<std::uint8_t>& out_payload);

}
