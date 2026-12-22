#pragma once

#include "matrix_native/module_hooks.hpp"

namespace matrix_native {

[[nodiscard]] bool InstallGpuHooks(RuntimeState& state);
[[nodiscard]] bool InstallAdapterHooks(RuntimeState& state);
[[nodiscard]] bool InstallRegistryHooks(RuntimeState& state);
[[nodiscard]] bool InstallSmbiosHooks(RuntimeState& state);
[[nodiscard]] bool InstallWmiHooks(RuntimeState& state);
[[nodiscard]] bool InstallAccountHooks(RuntimeState& state);

[[nodiscard]] bool InstallProcessBypassHooks(RuntimeState& state);
[[nodiscard]] bool InstallNetworkBypassHooks(RuntimeState& state);
[[nodiscard]] bool InstallModuleBypassHooks(RuntimeState& state);

[[nodiscard]] bool InstallLoadLibraryTrigger(RuntimeState& state);

}
