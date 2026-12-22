#pragma once

#include "matrix_native/module_hooks.hpp"

#include <cstdint>
#include <string>
#include <vector>

namespace matrix_native {

[[nodiscard]] bool InitializeProfileFromBootstrap(RuntimeState& state);

[[nodiscard]] bool StartIpcServer(RuntimeState& state);

void StopIpcServer(RuntimeState& state);

}
