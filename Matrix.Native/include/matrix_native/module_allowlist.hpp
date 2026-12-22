#pragma once

#include <cstddef>
#include <span>
#include <string_view>

namespace matrix_native {

[[nodiscard]] std::span<const std::wstring_view> GetAllowedModuleNames() noexcept;
[[nodiscard]] bool IsAllowedModuleName(std::wstring_view base_name) noexcept;

}
