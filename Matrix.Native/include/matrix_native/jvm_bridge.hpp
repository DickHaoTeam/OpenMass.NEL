#pragma once

#include "matrix_native/jni_abi.hpp"
#include "matrix_native/module_hooks.hpp"

#include <cstddef>
#include <cstdint>

namespace matrix_native {

[[nodiscard]] bool InstallJavaNetworkHooks(RuntimeState& state, jni::JNIEnv* env);

[[nodiscard]] bool StartJvmPipeline(RuntimeState& state);

[[nodiscard]] std::uint32_t ExecuteSyncTokenOperation(RuntimeState& state, bool logout,
                                                      const std::uint16_t* utf16_units, std::size_t unit_count);

}
