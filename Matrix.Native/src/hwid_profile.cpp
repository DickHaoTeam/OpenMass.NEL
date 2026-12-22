#include "matrix_native/hwid_profile.hpp"

#include <nlohmann/json.hpp>

#include <algorithm>
#include <charconv>
#include <utility>

namespace matrix_native {

namespace {

using Json = nlohmann::json;

bool ReadOptionalString(const Json& obj, const char* key, std::string& out, std::string& err) {
    if (!obj.contains(key)) {
        return true;
    }
    if (!obj[key].is_string()) {
        err = std::string(key) + " must be a string";
        return false;
    }
    out = obj[key].get<std::string>();
    return true;
}

bool ReadOptionalBool(const Json& obj, const char* key, bool& out, std::string& err) {
    if (!obj.contains(key)) {
        return true;
    }
    if (!obj[key].is_boolean()) {
        err = std::string(key) + " must be a boolean";
        return false;
    }
    out = obj[key].get<bool>();
    return true;
}

bool ReadOptionalUint64(const Json& obj, const char* key, std::uint64_t& out, std::string& err) {
    if (!obj.contains(key)) {
        return true;
    }
    if (!obj[key].is_number_unsigned()) {
        err = std::string(key) + " must be an unsigned integer";
        return false;
    }
    out = obj[key].get<std::uint64_t>();
    return true;
}

constexpr int HexNibble(char ch) noexcept {
    if (ch >= '0' && ch <= '9')
        return ch - '0';
    if (ch >= 'a' && ch <= 'f')
        return ch - 'a' + 10;
    if (ch >= 'A' && ch <= 'F')
        return ch - 'A' + 10;
    return -1;
}

constexpr bool IsHexChar(char ch) noexcept {
    return HexNibble(ch) >= 0;
}

constexpr bool IsUpperHexChar(char ch) noexcept {
    return (ch >= '0' && ch <= '9') || (ch >= 'A' && ch <= 'F');
}

constexpr std::string_view kUpperHexDigits = "0123456789ABCDEF";

std::vector<std::string_view> SplitBy(std::string_view text, char delim) {
    std::vector<std::string_view> parts;
    std::size_t start = 0;
    while (start <= text.size()) {
        const std::size_t pos = text.find(delim, start);
        if (pos == std::string_view::npos) {
            parts.push_back(text.substr(start));
            break;
        }
        parts.push_back(text.substr(start, pos - start));
        start = pos + 1;
    }
    return parts;
}

}

std::uint64_t Fnv1a64(const std::uint8_t* data, std::size_t size) noexcept {
    std::uint64_t hash = 0xCBF29CE484222325ULL;
    for (std::size_t i = 0; i < size; ++i) {
        hash ^= static_cast<std::uint64_t>(data[i]);
        hash *= 0x100000001B3ULL;
    }
    return hash;
}

std::uint64_t Fnv1a64(std::string_view text) noexcept {
    return Fnv1a64(reinterpret_cast<const std::uint8_t*>(text.data()), text.size());
}

std::uint64_t MixEnvelopeHash64(std::uint64_t seed, const std::uint8_t* data, std::size_t size) noexcept {
    std::uint64_t h = seed;
    for (std::size_t i = 0; i < size; ++i) {
        h = (h ^ static_cast<std::uint64_t>(data[i])) * kEnvelopeHashMult;
    }
    return h;
}

void XorShift64StarTransform(std::uint64_t seed, std::uint8_t* data, std::size_t size) noexcept {
    std::uint64_t state = seed;
    for (std::size_t i = 0; i < size; ++i) {
        state ^= state >> 12u;
        state ^= state << 25u;
        state ^= state >> 27u;
        const auto keystream = static_cast<std::uint8_t>((state * kXorShiftStarMult) >> 56u);
        data[i] ^= keystream;
    }
}

bool DecodeHex(std::string_view hex, std::vector<std::uint8_t>& out_bytes, std::string& out_error) {
    out_bytes.clear();
    if (hex.empty() || (hex.size() & 1u) != 0u) {
        out_error = "profile envelope contains invalid hex length";
        return false;
    }
    out_bytes.reserve(hex.size() / 2);
    for (std::size_t i = 0; i < hex.size(); i += 2) {
        const int hi = HexNibble(hex[i]);
        const int lo = HexNibble(hex[i + 1]);
        if (hi < 0 || lo < 0) {
            out_bytes.clear();
            out_error = "profile envelope contains invalid hex";
            return false;
        }
        out_bytes.push_back(static_cast<std::uint8_t>((static_cast<unsigned>(hi) << 4u) | static_cast<unsigned>(lo)));
    }
    return true;
}

bool ParseProfileEnvelopeV1(std::string_view envelope, ProfileEnvelope& out, std::string& out_error) {
    out = {};
    const auto parts = SplitBy(envelope, '|');
    if (parts.size() != 4 || parts[0] != "v1") {
        out_error = "profile envelope format is invalid";
        return false;
    }
    if (parts[1].size() != 16 || parts[3].size() != 16 || !std::ranges::all_of(parts[1], IsHexChar) ||
        !std::ranges::all_of(parts[3], IsHexChar)) {
        out_error = "profile envelope hash is invalid";
        return false;
    }
    std::vector<std::uint8_t> bytes;
    if (!DecodeHex(parts[2], bytes, out_error)) {
        return false;
    }
    out.version = std::string(parts[0]);
    out.salt_hex = std::string(parts[1]);
    out.hash_hex = std::string(parts[3]);
    out.payload_bytes = std::move(bytes);
    return true;
}

namespace {

std::string EncodeHexUpper(const std::uint8_t* data, std::size_t size) {
    std::string out(size * 2, '0');
    for (std::size_t i = 0; i < size; ++i) {
        out[i * 2] = kUpperHexDigits[(static_cast<unsigned>(data[i]) >> 4u) & 0xFu];
        out[i * 2 + 1] = kUpperHexDigits[data[i] & 0xFu];
    }
    return out;
}

std::string FormatU64HexUpper(std::uint64_t value) {
    std::string out(16, '0');
    for (std::size_t i = 0; i < 16; ++i) {
        out[15 - i] = kUpperHexDigits[(value >> (i * 4)) & 0xFu];
    }
    return out;
}

bool ParseU64Hex16(std::string_view hex, std::uint64_t& out) noexcept {
    if (hex.size() != 16) {
        return false;
    }
    std::uint64_t val = 0;
    for (char ch : hex) {
        const int nib = HexNibble(ch);
        if (nib < 0) {
            return false;
        }
        val = (val << 4u) | static_cast<std::uint64_t>(nib);
    }
    out = val;
    return true;
}

std::uint64_t MixSaltAndPayload(std::uint64_t seed, const std::uint8_t* salt, std::size_t salt_size,
                                const std::uint8_t* payload, std::size_t payload_size) noexcept {
    std::uint64_t h = MixEnvelopeHash64(seed, salt, salt_size);
    return MixEnvelopeHash64(h, payload, payload_size);
}

}

std::string EncodeProfileEnvelopeV1(const std::array<std::uint8_t, 8>& salt_bytes, std::string_view plaintext_utf8) {
    std::vector<std::uint8_t> cipher(reinterpret_cast<const std::uint8_t*>(plaintext_utf8.data()),
                                     reinterpret_cast<const std::uint8_t*>(plaintext_utf8.data()) +
                                         plaintext_utf8.size());
    const std::uint64_t stream_seed = MixEnvelopeHash64(kEnvelopeHashSeedB, salt_bytes.data(), salt_bytes.size());
    XorShift64StarTransform(stream_seed, cipher.data(), cipher.size());
    const std::uint64_t tag =
        MixSaltAndPayload(kEnvelopeHashSeedA, salt_bytes.data(), salt_bytes.size(), cipher.data(), cipher.size());
    return "v1|" + EncodeHexUpper(salt_bytes.data(), salt_bytes.size()) + "|" +
           EncodeHexUpper(cipher.data(), cipher.size()) + "|" + FormatU64HexUpper(tag);
}

bool VerifyAndDecodeProfileEnvelopeV1(std::string_view envelope, std::string& out_plaintext_utf8,
                                      std::string& out_error) {
    out_plaintext_utf8.clear();
    ProfileEnvelope parsed;
    if (!ParseProfileEnvelopeV1(envelope, parsed, out_error)) {
        return false;
    }
    std::vector<std::uint8_t> salt_bytes;
    if (!DecodeHex(parsed.salt_hex, salt_bytes, out_error) || salt_bytes.size() != 8u) {
        out_error = "profile envelope hash is invalid";
        return false;
    }
    std::uint64_t expected_tag = 0;
    if (!ParseU64Hex16(parsed.hash_hex, expected_tag)) {
        out_error = "profile envelope hash is invalid";
        return false;
    }
    const std::uint64_t actual_tag = MixSaltAndPayload(kEnvelopeHashSeedA, salt_bytes.data(), salt_bytes.size(),
                                                       parsed.payload_bytes.data(), parsed.payload_bytes.size());
    if (actual_tag != expected_tag) {
        out_error = "profile envelope hash mismatch";
        return false;
    }
    const std::uint64_t stream_seed = MixEnvelopeHash64(kEnvelopeHashSeedB, salt_bytes.data(), salt_bytes.size());
    XorShift64StarTransform(stream_seed, parsed.payload_bytes.data(), parsed.payload_bytes.size());
    out_plaintext_utf8.assign(reinterpret_cast<const char*>(parsed.payload_bytes.data()), parsed.payload_bytes.size());
    return true;
}

std::string ComputeAuthorizationDigestV1(std::string_view timestamp_str, std::string_view nonce_upper_hex32,
                                         std::string_view processor_id, std::string_view system_uuid) {
    std::string material;
    material.reserve(timestamp_str.size() + nonce_upper_hex32.size() + processor_id.size() + system_uuid.size() + 3);
    material.append(timestamp_str);
    material.push_back('|');
    material.append(nonce_upper_hex32);
    material.push_back('|');
    material.append(processor_id);
    material.push_back('|');
    material.append(system_uuid);

    std::array<std::uint64_t, 4> state = kAuthDigestSeeds;
    for (unsigned char ch : material) {
        for (std::uint64_t& lane : state) {
            lane = (lane ^ static_cast<std::uint64_t>(ch)) * kAuthDigestPrime;
            lane = (lane ^ (lane >> 29u)) * kAuthDigestFinalMult;
        }
    }
    std::string out;
    out.reserve(kAuthDigestHexLength);
    for (std::uint64_t lane : state) {
        out.append(FormatU64HexUpper(lane));
    }
    return out;
}

bool IsValidUpperHexNonce32(std::string_view nonce) noexcept {
    return nonce.size() == kAuthNonceHexLength && std::ranges::all_of(nonce, IsUpperHexChar);
}

bool ValidateAuthTimestampWindow(std::int64_t auth_ts_unix, std::int64_t now_unix) noexcept {
    return auth_ts_unix >= now_unix - kAuthTimestampWindowSeconds &&
           auth_ts_unix <= now_unix + kAuthTimestampWindowSeconds;
}

bool ParseAuthorizationV1(std::string_view text, AuthorizationToken& out, std::string& out_error) {
    out = {};
    const auto parts = SplitBy(text, '|');
    if (parts.size() != 4 || parts[0] != "v1") {
        out_error = "authorization format is invalid";
        return false;
    }
    std::uint64_t ts = 0;
    const auto [ptr, ec] = std::from_chars(parts[1].data(), parts[1].data() + parts[1].size(), ts);
    if (ec != std::errc{} || ptr != parts[1].data() + parts[1].size()) {
        out_error = "authorization timestamp is invalid";
        return false;
    }
    if (!IsValidUpperHexNonce32(parts[2])) {
        out_error = "authorization nonce is invalid";
        return false;
    }
    if (parts[3].size() != kAuthDigestHexLength || !std::ranges::all_of(parts[3], IsUpperHexChar)) {
        out_error = "authorization digest mismatch";
        return false;
    }
    out.version = std::string(parts[0]);
    out.timestamp_unix = ts;
    out.nonce = std::string(parts[2]);
    out.digest_hex = std::string(parts[3]);
    return true;
}

bool IsValidDirectoryName(std::string_view name) noexcept {
    if (name.empty() || name == "." || name == "..") {
        return false;
    }
    constexpr std::string_view kForbidden = R"(<>:"/\|?*)";
    for (char ch : name) {
        if (kForbidden.find(ch) != std::string_view::npos) {
            return false;
        }
    }
    return true;
}

bool IsValidMacFormat(std::string_view mac) noexcept {
    if (mac.size() != 17) {
        return false;
    }
    const char sep = mac[2];
    if (sep != ':' && sep != '-') {
        return false;
    }
    for (std::size_t i = 0; i < mac.size(); ++i) {
        if ((i + 1) % 3 == 0) {
            if (mac[i] != sep)
                return false;
        } else {
            if (HexNibble(mac[i]) < 0)
                return false;
        }
    }
    return true;
}

bool HwidProfile::LoadFromJson(std::string_view json_text, std::string& out_error) {
    *this = {};
    Json root;
    try {
        root = Json::parse(json_text.begin(), json_text.end());
    } catch (const std::exception& ex) {
        out_error = ex.what();
        return false;
    }
    if (!root.is_object()) {
        out_error = "profile root must be a JSON object";
        return false;
    }

    if (!root.contains("profile_schema_version") || !root["profile_schema_version"].is_number_unsigned()) {
        out_error = "profile_schema_version must be 2";
        return false;
    }
    profile_schema_version = root["profile_schema_version"].get<std::uint32_t>();
    if (profile_schema_version != 2u) {
        out_error = "profile_schema_version must be 2";
        return false;
    }

    if (!ReadOptionalString(root, "authorization", authorization_raw, out_error) ||
        !ReadOptionalBool(root, "hwid_spoof", flags.hwid_spoof, out_error) ||
        !ReadOptionalBool(root, "packet_redirect", flags.packet_redirect, out_error) ||
        !ReadOptionalBool(root, "packet_redirect_old", flags.packet_redirect_old, out_error) ||
        !ReadOptionalBool(root, "ghost_client", flags.ghost_client, out_error) ||
        !ReadOptionalBool(root, "module_bypass", flags.module_bypass, out_error) ||
        !ReadOptionalBool(root, "network_bypass", flags.network_bypass, out_error) ||
        !ReadOptionalBool(root, "process_bypass", flags.process_bypass, out_error) ||
        !ReadOptionalUint64(root, "mass_winui_process_id", mass_winui_process_id, out_error) ||
        !ReadOptionalString(root, "title", title, out_error) ||
        !ReadOptionalString(root, "subtitle", subtitle, out_error) ||
        !ReadOptionalString(root, "wpf_launcher_path", wpf_launcher_path, out_error) ||
        !ReadOptionalString(root, "java_path", java_path, out_error) ||
        !ReadOptionalString(root, "processor_id", processor_id, out_error) ||
        !ReadOptionalString(root, "processor_name", processor_name, out_error) ||
        !ReadOptionalString(root, "processor_description", processor_description, out_error) ||
        !ReadOptionalString(root, "processor_vendor_id", processor_vendor_id, out_error) ||
        !ReadOptionalString(root, "processor_socket", processor_socket, out_error) ||
        !ReadOptionalString(root, "processor_manufacturer", processor_manufacturer, out_error) ||
        !ReadOptionalString(root, "bios_release_date", bios_release_date, out_error) ||
        !ReadOptionalString(root, "bios_vendor", bios_vendor, out_error) ||
        !ReadOptionalString(root, "bios_version", bios_version, out_error) ||
        !ReadOptionalString(root, "gpu_name", gpu_name, out_error) ||
        !ReadOptionalString(root, "gpu_vendor", gpu_vendor, out_error) ||
        !ReadOptionalString(root, "baseboard_manufacturer", baseboard_manufacturer, out_error) ||
        !ReadOptionalString(root, "baseboard_product", baseboard_product, out_error) ||
        !ReadOptionalString(root, "baseboard_serial_number", baseboard_serial_number, out_error) ||
        !ReadOptionalString(root, "baseboard_version", baseboard_version, out_error) ||
        !ReadOptionalString(root, "system_uuid", system_uuid, out_error) ||
        !ReadOptionalString(root, "system_manufacturer", system_manufacturer, out_error) ||
        !ReadOptionalString(root, "system_product", system_product, out_error) ||
        !ReadOptionalString(root, "system_sku", system_sku, out_error) ||
        !ReadOptionalString(root, "system_version", system_version, out_error)) {
        return false;
    }

    if (!authorization_raw.empty()) {
        AuthorizationToken tok;
        if (!ParseAuthorizationV1(authorization_raw, tok, out_error)) {
            return false;
        }
        authorization = std::move(tok);
    }

    if (root.contains("adapters")) {
        if (!root["adapters"].is_array()) {
            out_error = "adapters must be an array";
            return false;
        }
        for (const Json& item : root["adapters"]) {
            if (!item.is_object()) {
                out_error = "adapters entry must be an object";
                return false;
            }
            AdapterProfileEntry e;
            if (!ReadOptionalString(item, "name", e.name, out_error) ||
                !ReadOptionalString(item, "description", e.description, out_error) ||
                !ReadOptionalString(item, "mac_address", e.mac_address, out_error) ||
                !ReadOptionalString(item, "ipv4_address", e.ipv4_address, out_error) ||
                !ReadOptionalString(item, "ipv6_address", e.ipv6_address, out_error) ||
                !ReadOptionalString(item, "interface_name", e.interface_name, out_error) ||
                !ReadOptionalString(item, "interface_description", e.interface_description, out_error)) {
                return false;
            }
            if (!e.mac_address.empty() && !IsValidMacFormat(e.mac_address)) {
                out_error = "invalid mac_address";
                return false;
            }
            adapters.push_back(std::move(e));
        }
    }

    if (root.contains("memory_devices")) {
        if (!root["memory_devices"].is_array()) {
            out_error = "memory_devices must be an array";
            return false;
        }
        for (const Json& item : root["memory_devices"]) {
            if (!item.is_object()) {
                out_error = "memory_devices entry must be an object";
                return false;
            }
            MemoryDeviceProfileEntry e;
            if (!ReadOptionalString(item, "bank_locator", e.bank_locator, out_error) ||
                !ReadOptionalString(item, "device_locator", e.device_locator, out_error) ||
                !ReadOptionalString(item, "manufacturer", e.manufacturer, out_error) ||
                !ReadOptionalString(item, "part_number", e.part_number, out_error) ||
                !ReadOptionalString(item, "serial_number", e.serial_number, out_error)) {
                return false;
            }
            memory_devices.push_back(std::move(e));
        }
    }

    if (root.contains("disks")) {
        if (!root["disks"].is_array()) {
            out_error = "disks must be an array";
            return false;
        }
        for (const Json& item : root["disks"]) {
            if (!item.is_object()) {
                out_error = "disks entry must be an object";
                return false;
            }
            DiskProfileEntry e;
            if (!ReadOptionalString(item, "serial_number", e.serial_number, out_error) ||
                !ReadOptionalString(item, "device_id", e.device_id, out_error) ||
                !ReadOptionalString(item, "model", e.model, out_error)) {
                return false;
            }
            disks.push_back(std::move(e));
        }
    }

    if (root.contains("user_list_info")) {
        if (!root["user_list_info"].is_array()) {
            out_error = "user_list_info must be an array";
            return false;
        }
        for (const Json& item : root["user_list_info"]) {
            if (!item.is_string()) {
                out_error = "user_list_info entries must be strings";
                return false;
            }
            std::string dir_name = item.get<std::string>();
            if (!IsValidDirectoryName(dir_name)) {
                out_error = "user_list_info entries must be directory names";
                return false;
            }
            user_list_info.push_back(std::move(dir_name));
        }
    }

    loaded = true;
    return true;
}

}
