#pragma once

#include <span>
#include <string_view>

namespace matrix_native {

struct HookSpec {
    std::string_view subsystem;
    std::string_view module_name;
    std::string_view target_symbol;
    std::string_view mechanism;
    std::string_view purpose;
};

struct SpoofFieldSpec {
    std::string_view category;
    std::string_view name;
};

[[nodiscard]] std::span<const HookSpec> GetVerifiedHookCatalog() noexcept;

[[nodiscard]] std::span<const std::string_view> GetSmbiosSpoofFields() noexcept;

[[nodiscard]] std::span<const SpoofFieldSpec> GetWmiSpoofFields() noexcept;

[[nodiscard]] std::span<const std::string_view> GetRegistrySpoofValueNames() noexcept;

}
