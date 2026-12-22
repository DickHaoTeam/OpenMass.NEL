#pragma once

#include <windows.h>

namespace matrix_native {

[[nodiscard]] bool UnlinkModuleFromPeb(HMODULE module) noexcept;

}
