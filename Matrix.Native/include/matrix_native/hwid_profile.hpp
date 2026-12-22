#pragma once

#include <array>
#include <cstdint>
#include <optional>
#include <string>
#include <string_view>
#include <vector>

namespace matrix_native {

struct ProfileFeatureFlags {
    bool hwid_spoof = false;
    bool packet_redirect = false;
    bool packet_redirect_old = false;
    bool ghost_client = false;
    bool module_bypass = false;
    bool network_bypass = false;
    bool process_bypass = false;
};

struct AdapterProfileEntry {
    std::string name;
    std::string description;
    std::string mac_address;
    std::string ipv4_address;
    std::string ipv6_address;
    std::string interface_name;
    std::string interface_description;
};

struct MemoryDeviceProfileEntry {
    std::string bank_locator;
    std::string device_locator;
    std::string manufacturer;
    std::string part_number;
    std::string serial_number;
};

struct DiskProfileEntry {
    std::string serial_number;
    std::string device_id;
    std::string model;
};

struct AuthorizationToken {
    std::string version;
    std::uint64_t timestamp_unix = 0;
    std::string nonce;
    std::string digest_hex;
};

struct ProfileEnvelope {
    std::string version;
    std::string salt_hex;
    std::string hash_hex;
    std::vector<std::uint8_t> payload_bytes;
};

struct HwidProfile {
    bool loaded = false;
    std::uint32_t profile_schema_version = 0;
    std::uint64_t mass_winui_process_id = 0;

    std::string authorization_raw;
    std::optional<AuthorizationToken> authorization;
    ProfileFeatureFlags flags;

    std::string title;
    std::string subtitle;
    std::string wpf_launcher_path;
    std::string java_path;

    std::string processor_id;
    std::string processor_name;
    std::string processor_description;
    std::string processor_vendor_id;
    std::string processor_socket;
    std::string processor_manufacturer;

    std::string bios_release_date;
    std::string bios_vendor;
    std::string bios_version;

    std::string gpu_name;
    std::string gpu_vendor;

    std::string baseboard_manufacturer;
    std::string baseboard_product;
    std::string baseboard_serial_number;
    std::string baseboard_version;

    std::string system_uuid;
    std::string system_manufacturer;
    std::string system_product;
    std::string system_sku;
    std::string system_version;

    std::vector<AdapterProfileEntry> adapters;
    std::vector<MemoryDeviceProfileEntry> memory_devices;
    std::vector<DiskProfileEntry> disks;
    std::vector<std::string> user_list_info;

    [[nodiscard]] bool LoadFromJson(std::string_view json_text, std::string& out_error);
};

[[nodiscard]] std::uint64_t Fnv1a64(const std::uint8_t* data, std::size_t size) noexcept;
[[nodiscard]] std::uint64_t Fnv1a64(std::string_view text) noexcept;

inline constexpr std::uint64_t kEnvelopeHashSeedA = 0xD2C1A823284CEA16ULL;
inline constexpr std::uint64_t kEnvelopeHashSeedB = 0xC6A4A7935BD1E995ULL;
inline constexpr std::uint64_t kEnvelopeHashMult = 0x9E3779B185EBCA87ULL;
inline constexpr std::uint64_t kXorShiftStarMult = 0x2545F4914F6CDD1DULL;

[[nodiscard]] std::uint64_t MixEnvelopeHash64(std::uint64_t seed, const std::uint8_t* data, std::size_t size) noexcept;
void XorShift64StarTransform(std::uint64_t seed, std::uint8_t* data, std::size_t size) noexcept;

[[nodiscard]] bool DecodeHex(std::string_view hex, std::vector<std::uint8_t>& out_bytes, std::string& out_error);

[[nodiscard]] bool ParseProfileEnvelopeV1(std::string_view envelope, ProfileEnvelope& out, std::string& out_error);

[[nodiscard]] std::string EncodeProfileEnvelopeV1(const std::array<std::uint8_t, 8>& salt_bytes,
                                                  std::string_view plaintext_utf8);
[[nodiscard]] bool VerifyAndDecodeProfileEnvelopeV1(std::string_view envelope, std::string& out_plaintext_utf8,
                                                    std::string& out_error);

inline constexpr std::int64_t kAuthTimestampWindowSeconds = 60;
inline constexpr std::size_t kAuthNonceHexLength = 32u;
inline constexpr std::size_t kAuthDigestHexLength = 64u;
inline constexpr std::array<std::uint64_t, 4> kAuthDigestSeeds = {
    0x14650FB0739D0383ULL,
    0x00000100000001B3ULL,
    0xD6E8FEB86659FD93ULL,
    0xA0761D6478BD642FULL,
};
inline constexpr std::uint64_t kAuthDigestPrime = 0x00000100000001B3ULL;
inline constexpr std::uint64_t kAuthDigestFinalMult = 0x9E3779B185EBCA87ULL;

[[nodiscard]] std::string ComputeAuthorizationDigestV1(std::string_view timestamp_str,
                                                       std::string_view nonce_upper_hex32,
                                                       std::string_view processor_id, std::string_view system_uuid);

[[nodiscard]] bool ParseAuthorizationV1(std::string_view text, AuthorizationToken& out, std::string& out_error);
[[nodiscard]] bool ValidateAuthTimestampWindow(std::int64_t auth_ts_unix, std::int64_t now_unix) noexcept;
[[nodiscard]] bool IsValidUpperHexNonce32(std::string_view nonce) noexcept;
[[nodiscard]] bool IsValidDirectoryName(std::string_view name) noexcept;
[[nodiscard]] bool IsValidMacFormat(std::string_view mac) noexcept;

}
