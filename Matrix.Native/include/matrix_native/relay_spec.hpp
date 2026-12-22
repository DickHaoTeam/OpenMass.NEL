#pragma once

#include <cstddef>
#include <span>
#include <string>
#include <string_view>

namespace matrix_native::relay {

struct RedirectMethodSpec {
    std::string_view source_method;
    std::string_view source_descriptor;
    std::string_view target_class_desc;
    std::string_view target_method;
};

[[nodiscard]] std::span<const RedirectMethodSpec> GetSyncTokenRedirectSpecs() noexcept;

[[nodiscard]] std::span<const std::string_view> GetSyncTokenStatusCodes() noexcept;

[[nodiscard]] std::span<const std::string_view> GetSyntheticNameDictionary() noexcept;

[[nodiscard]] bool MatchesAntiCheatNoticeForm(std::string_view channel, std::string_view json_payload) noexcept;

[[nodiscard]] std::string FormatSyntheticClassName(std::size_t first_idx, std::size_t second_idx);

}
