#include "matrix_native/smbios_rewrite.hpp"

#include <algorithm>
#include <array>
#include <cstring>
#include <format>

namespace matrix_native {

namespace {

int HexNibble(char ch) noexcept {
    if (ch >= '0' && ch <= '9')
        return ch - '0';
    if (ch >= 'a' && ch <= 'f')
        return ch - 'a' + 10;
    if (ch >= 'A' && ch <= 'F')
        return ch - 'A' + 10;
    return -1;
}

std::uint16_t ReadU16(std::span<const std::uint8_t> data, std::size_t off) noexcept {
    return static_cast<std::uint16_t>(data[off] | (static_cast<std::uint16_t>(data[off + 1]) << 8u));
}

std::uint32_t ReadU32(std::span<const std::uint8_t> data, std::size_t off) noexcept {
    return static_cast<std::uint32_t>(data[off]) | (static_cast<std::uint32_t>(data[off + 1]) << 8u) |
           (static_cast<std::uint32_t>(data[off + 2]) << 16u) | (static_cast<std::uint32_t>(data[off + 3]) << 24u);
}

void WriteU32(std::vector<std::uint8_t>& out, std::size_t off, std::uint32_t v) {
    out[off] = static_cast<std::uint8_t>(v & 0xFFu);
    out[off + 1] = static_cast<std::uint8_t>((v >> 8u) & 0xFFu);
    out[off + 2] = static_cast<std::uint8_t>((v >> 16u) & 0xFFu);
    out[off + 3] = static_cast<std::uint8_t>((v >> 24u) & 0xFFu);
}

std::string DeterministicSerial(std::string_view material, std::size_t hex_count) {
    const std::uint64_t h = Fnv1a64(material);
    constexpr std::string_view kHex = "0123456789ABCDEF";
    std::string out;
    out.reserve(hex_count);
    std::uint64_t state = h;
    for (std::size_t i = 0; i < hex_count; ++i) {
        if ((i % 16u) == 0u && i != 0u) {
            state = (state ^ (state >> 27u)) * 0x2545F4914F6CDD1DULL + 0x9E3779B97F4A7C15ULL;
        }
        out.push_back(kHex[(state >> ((i % 16u) * 4u)) & 0xFu]);
    }
    return out;
}

struct StringSet {
    std::vector<std::string> strings;
};

bool ParseStringSet(std::span<const std::uint8_t> data, std::size_t& pos, StringSet& out) {
    out.strings.clear();
    if (pos >= data.size()) {
        return false;
    }
    if (data[pos] == 0) {
        if (pos + 1 >= data.size() || data[pos + 1] != 0) {
            return false;
        }
        pos += 2;
        return true;
    }
    while (pos < data.size()) {
        const std::size_t start = pos;
        while (pos < data.size() && data[pos] != 0) {
            ++pos;
        }
        if (pos >= data.size()) {
            return false;
        }
        out.strings.emplace_back(reinterpret_cast<const char*>(data.data() + start), pos - start);
        ++pos;
        if (pos >= data.size()) {
            return false;
        }
        if (data[pos] == 0) {
            ++pos;
            return true;
        }
    }
    return false;
}

void AppendEncodedStringSet(std::vector<std::uint8_t>& out, const StringSet& set) {
    if (set.strings.empty()) {
        out.push_back(0);
        out.push_back(0);
        return;
    }
    for (const std::string& s : set.strings) {
        out.insert(out.end(), s.begin(), s.end());
        out.push_back(0);
    }
    out.push_back(0);
}

struct OverrideContext {
    const HwidProfile& profile;
    std::size_t memory_index = 0;
};

const std::string* ReplacementFor(std::uint8_t type, std::uint8_t offset, OverrideContext& ctx, std::string& scratch) {
    const HwidProfile& p = ctx.profile;
    auto use = [&](const std::string& value) -> const std::string* { return value.empty() ? nullptr : &value; };

    switch (type) {
    case 0:
        if (offset == 0x04)
            return use(p.bios_vendor);
        if (offset == 0x05)
            return use(p.bios_version);
        if (offset == 0x08)
            return use(p.bios_release_date);
        break;
    case 1:
        if (offset == 0x04)
            return use(p.system_manufacturer);
        if (offset == 0x05)
            return use(p.system_product);
        if (offset == 0x06)
            return use(p.system_version);
        if (offset == 0x07) {
            scratch = DeterministicSerial(std::string(p.system_uuid) + "|system.serial_number", 16);
            return &scratch;
        }
        if (offset == 0x19)
            return use(p.system_sku);
        break;
    case 2:
        if (offset == 0x04)
            return use(p.baseboard_manufacturer);
        if (offset == 0x05)
            return use(p.baseboard_product);
        if (offset == 0x06)
            return use(p.baseboard_version);
        if (offset == 0x07)
            return use(p.baseboard_serial_number);
        break;
    case 3:
        if (offset == 0x07) {
            scratch = p.baseboard_serial_number.empty()
                          ? DeterministicSerial(std::string(p.system_uuid) + "|chassis.serial_number", 16)
                          : DeterministicSerial(p.baseboard_serial_number + "|chassis.serial_number", 16);
            return &scratch;
        }
        break;
    case 4:
        if (offset == 0x04)
            return use(p.processor_socket);
        if (offset == 0x07)
            return use(p.processor_manufacturer);
        if (offset == 0x10)
            return use(p.processor_name);
        if (offset == 0x20) {
            scratch = DeterministicSerial(std::string(p.processor_id) + "|processor.serial_number", 16);
            return &scratch;
        }
        break;
    case 17: {
        if (ctx.memory_index >= p.memory_devices.size()) {
            return nullptr;
        }
        const MemoryDeviceProfileEntry& e = p.memory_devices[ctx.memory_index];
        if (offset == 0x10)
            return use(e.device_locator);
        if (offset == 0x11)
            return use(e.bank_locator);
        if (offset == 0x15)
            return use(e.manufacturer);
        if (offset == 0x16)
            return use(e.serial_number);
        if (offset == 0x18)
            return use(e.part_number);
        break;
    }
    default:
        break;
    }
    return nullptr;
}

std::size_t FindOrAppendString(StringSet& set, std::string_view value) {
    for (std::size_t i = 0; i < set.strings.size(); ++i) {
        if (set.strings[i] == value) {
            return i + 1;
        }
    }
    set.strings.emplace_back(value);
    return set.strings.size();
}

}

bool TryParseUuidCanonical(std::string_view text, std::uint8_t out[16]) noexcept {
    if (out == nullptr) {
        return false;
    }
    std::array<std::uint8_t, 16> bytes{};
    std::size_t nibble_index = 0;
    int pending = -1;
    for (char ch : text) {
        if (ch == '-' || ch == '{' || ch == '}') {
            continue;
        }
        const int nib = HexNibble(ch);
        if (nib < 0) {
            return false;
        }
        if (pending < 0) {
            pending = nib;
        } else {
            if (nibble_index >= 16) {
                return false;
            }
            bytes[nibble_index++] = static_cast<std::uint8_t>((pending << 4) | nib);
            pending = -1;
        }
    }
    if (pending >= 0 || nibble_index != 16) {
        return false;
    }
    std::memcpy(out, bytes.data(), 16);
    return true;
}

std::string FormatUuidLower(const std::uint8_t bytes[16]) {
    constexpr std::string_view kHex = "0123456789abcdef";
    std::string out;
    out.reserve(36);
    auto hex = [&](std::size_t i) {
        out.push_back(kHex[(bytes[i] >> 4u) & 0xFu]);
        out.push_back(kHex[bytes[i] & 0xFu]);
    };
    for (std::size_t i = 0; i < 4; ++i)
        hex(i);
    out.push_back('-');
    for (std::size_t i = 4; i < 6; ++i)
        hex(i);
    out.push_back('-');
    for (std::size_t i = 6; i < 8; ++i)
        hex(i);
    out.push_back('-');
    for (std::size_t i = 8; i < 10; ++i)
        hex(i);
    out.push_back('-');
    for (std::size_t i = 10; i < 16; ++i)
        hex(i);
    return out;
}

bool FormatUuidToSmbiosOrder(const std::uint8_t canonical[16], std::uint8_t out[16]) noexcept {
    if (canonical == nullptr || out == nullptr) {
        return false;
    }
    out[0] = canonical[3];
    out[1] = canonical[2];
    out[2] = canonical[1];
    out[3] = canonical[0];
    out[4] = canonical[5];
    out[5] = canonical[4];
    out[6] = canonical[7];
    out[7] = canonical[6];
    std::memcpy(out + 8, canonical + 8, 8);
    return true;
}

bool RewriteSmbiosTable(std::span<const std::uint8_t> raw_table, const HwidProfile& profile,
                        std::vector<std::uint8_t>& out_bytes, std::string& out_error) {
    out_bytes.clear();
    out_error.clear();
    if (raw_table.size() < 8) {
        out_error = "header";
        return false;
    }
    const std::uint32_t table_length = ReadU32(raw_table, 4);
    if (table_length == 0 || raw_table.size() < 8 + static_cast<std::size_t>(table_length)) {
        out_error = "table-length";
        return false;
    }
    const auto table = raw_table.subspan(8, table_length);

    std::uint8_t uuid_canonical[16]{};
    std::uint8_t uuid_smbios[16]{};
    const bool have_uuid = TryParseUuidCanonical(profile.system_uuid, uuid_canonical);

    std::vector<std::uint8_t> rewritten;
    rewritten.reserve(raw_table.size() + 512);
    rewritten.insert(rewritten.end(), raw_table.begin(), raw_table.begin() + 8);
    std::vector<std::uint8_t> new_table;
    new_table.reserve(table_length + 512);

    OverrideContext ctx{profile, 0};
    std::size_t pos = 0;
    while (pos < table.size()) {
        if (pos + 4 > table.size()) {
            out_error = "structure-header";
            return false;
        }
        const std::uint8_t type = table[pos];
        const std::uint8_t length = table[pos + 1];
        if (length < 4 || pos + length > table.size()) {
            out_error = "structure-header";
            return false;
        }
        const std::span<const std::uint8_t> formatted = table.subspan(pos, length);
        std::size_t str_pos = pos + length;
        StringSet strings;
        if (!ParseStringSet(table, str_pos, strings)) {
            out_error = "string-terminator";
            return false;
        }

        std::vector<std::uint8_t> new_formatted(formatted.begin(), formatted.end());
        if (type == 1 && have_uuid && length >= 0x18) {
            if (FormatUuidToSmbiosOrder(uuid_canonical, uuid_smbios)) {
                std::memcpy(new_formatted.data() + 8, uuid_smbios, 16);
            }
        }

        static constexpr std::uint8_t kFieldOffsets[][8] = {
            {0x04, 0x05, 0x08, 0x00, 0x00, 0x00, 0x00, 0x00}, {0x04, 0x05, 0x06, 0x07, 0x19, 0x00, 0x00, 0x00},
            {0x04, 0x05, 0x06, 0x07, 0x00, 0x00, 0x00, 0x00}, {0x07, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00},
            {0x04, 0x07, 0x10, 0x20, 0x00, 0x00, 0x00, 0x00}, {0x10, 0x11, 0x15, 0x16, 0x18, 0x00, 0x00, 0x00},
        };
        const std::size_t row = type == 0    ? 0
                                : type == 1  ? 1
                                : type == 2  ? 2
                                : type == 3  ? 3
                                : type == 4  ? 4
                                : type == 17 ? 5
                                             : 6;
        if (row < 6) {
            for (std::size_t fi = 0; fi < 8; ++fi) {
                const std::uint8_t off = kFieldOffsets[row][fi];
                if (off == 0 || off >= length) {
                    continue;
                }
                std::string scratch;
                const std::string* repl = ReplacementFor(type, off, ctx, scratch);
                if (repl == nullptr || repl->empty()) {
                    continue;
                }

                if (new_formatted[off] > strings.strings.size()) {
                    continue;
                }
                const std::size_t new_index = FindOrAppendString(strings, *repl);
                if (new_index > 255) {
                    out_error = "output-overflow";
                    return false;
                }
                new_formatted[off] = static_cast<std::uint8_t>(new_index);
            }
        }

        if (type == 17) {
            ++ctx.memory_index;
        }

        new_table.insert(new_table.end(), new_formatted.begin(), new_formatted.end());
        AppendEncodedStringSet(new_table, strings);
        pos = str_pos;
    }

    if (new_table.empty()) {
        out_error = "structure-length";
        return false;
    }
    rewritten.insert(rewritten.end(), new_table.begin(), new_table.end());
    WriteU32(rewritten, 4, static_cast<std::uint32_t>(new_table.size()));
    out_bytes = std::move(rewritten);
    return true;
}

}
