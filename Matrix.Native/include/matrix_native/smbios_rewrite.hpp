#pragma once

#include "matrix_native/hwid_profile.hpp"

#include <cstdint>
#include <span>
#include <string>
#include <string_view>
#include <vector>

namespace matrix_native {

[[nodiscard]] bool TryParseUuidCanonical(std::string_view text, std::uint8_t out[16]) noexcept;
[[nodiscard]] std::string FormatUuidLower(const std::uint8_t bytes[16]);

[[nodiscard]] bool FormatUuidToSmbiosOrder(const std::uint8_t canonical[16], std::uint8_t out[16]) noexcept;

[[nodiscard]] bool RewriteSmbiosTable(std::span<const std::uint8_t> raw_table, const HwidProfile& profile,
                                      std::vector<std::uint8_t>& out_bytes, std::string& out_error);

}
