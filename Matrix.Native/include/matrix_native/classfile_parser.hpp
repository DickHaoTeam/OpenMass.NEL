#pragma once

#include <cstddef>
#include <cstdint>
#include <optional>
#include <span>
#include <string>
#include <string_view>
#include <vector>

namespace matrix_native::classfile {

struct ConstantPoolEntry {
    std::uint8_t tag = 0;
    std::string utf8;
    std::uint16_t index1 = 0;
    std::uint16_t index2 = 0;
};

struct MethodCodeLocation {
    std::string name;
    std::string descriptor;
    std::size_t code_attr_offset = 0;
    std::size_t bytecode_offset = 0;
    std::uint32_t bytecode_len = 0;
    std::uint16_t max_stack = 0;
    std::uint16_t max_locals = 0;
};

struct ParsedClassFile {
    std::uint16_t minor_version = 0;
    std::uint16_t major_version = 0;
    std::uint16_t access_flags = 0;
    std::string this_class;
    std::string super_class;
    std::vector<ConstantPoolEntry> constant_pool;
    std::vector<MethodCodeLocation> methods;
};

[[nodiscard]] bool ParseClassFile(std::span<const std::uint8_t> bytes, ParsedClassFile& out, std::string& out_error);

[[nodiscard]] std::optional<MethodCodeLocation> FindMethodCode(const ParsedClassFile& cf, std::string_view method_name,
                                                               std::string_view descriptor) noexcept;

}
