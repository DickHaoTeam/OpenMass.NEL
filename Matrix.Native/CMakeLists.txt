cmake_minimum_required(VERSION 3.20)
project(MatrixNative LANGUAGES C CXX)

if(POLICY CMP0135)
    cmake_policy(SET CMP0135 NEW)
endif()

set(CMAKE_C_EXTENSIONS OFF)
set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)

include(FetchContent)

find_package(nlohmann_json 3.11.3 CONFIG QUIET)
if(NOT TARGET nlohmann_json::nlohmann_json)
    FetchContent_Declare(nlohmann_json
        URL https://github.com/nlohmann/json/releases/download/v3.11.3/json.tar.xz
        SOURCE_SUBDIR __none__
    )
    FetchContent_MakeAvailable(nlohmann_json)
    add_library(nlohmann_json INTERFACE)
    add_library(nlohmann_json::nlohmann_json ALIAS nlohmann_json)
    if(EXISTS "${nlohmann_json_SOURCE_DIR}/single_include/nlohmann/json.hpp")
        target_include_directories(nlohmann_json INTERFACE "${nlohmann_json_SOURCE_DIR}/single_include")
    else()
        target_include_directories(nlohmann_json INTERFACE "${nlohmann_json_SOURCE_DIR}/include")
    endif()
endif()

find_package(minhook CONFIG QUIET)
if(NOT TARGET minhook::minhook)
    FetchContent_Declare(minhook
        GIT_REPOSITORY https://github.com/TsudaKageyu/minhook.git
        GIT_TAG 6c159f4e551edaff1bc00b4dd267fa53bfabca74
        SOURCE_SUBDIR __none__
    )
    FetchContent_MakeAvailable(minhook)
    add_library(minhook STATIC
        "${minhook_SOURCE_DIR}/src/buffer.c"
        "${minhook_SOURCE_DIR}/src/hook.c"
        "${minhook_SOURCE_DIR}/src/trampoline.c"
        "${minhook_SOURCE_DIR}/src/hde/hde64.c"
    )
    target_include_directories(minhook
        PUBLIC  "${minhook_SOURCE_DIR}/include"
        PRIVATE "${minhook_SOURCE_DIR}/src"
    )
    add_library(minhook::minhook ALIAS minhook)
endif()

add_library(matrix_native_options INTERFACE)
target_compile_features(matrix_native_options INTERFACE cxx_std_20)
target_compile_definitions(matrix_native_options INTERFACE
    WIN32_LEAN_AND_MEAN
    NOMINMAX
    UNICODE
    _UNICODE
)
if(MSVC)
    target_compile_options(matrix_native_options INTERFACE
        /W4
        /utf-8
        /permissive-
        /Zc:preprocessor
        /Zc:__cplusplus
    )
endif()

add_library(matrix_native_core STATIC
    src/classfile_edit.cpp
    src/classfile_parser.cpp
    src/hook_catalog.cpp
    src/hwid_profile.cpp
    src/ipc_protocol.cpp
    src/logger.cpp
    src/module_allowlist.cpp
    src/relay_spec.cpp
    src/smbios_rewrite.cpp
)
target_include_directories(matrix_native_core PUBLIC
    "${CMAKE_CURRENT_SOURCE_DIR}/include"
)
target_link_libraries(matrix_native_core
    PUBLIC
        bcrypt
        nlohmann_json::nlohmann_json
    PRIVATE
        matrix_native_options
)

add_library(Matrix.Native SHARED
    src/dllmain.cpp
    src/hook_account.cpp
    src/hook_adapter.cpp
    src/hook_gpu.cpp
    src/hook_loadlib.cpp
    src/hook_manager.cpp
    src/hook_module.cpp
    src/hook_network.cpp
    src/hook_process.cpp
    src/hook_registry.cpp
    src/hook_smbios.cpp
    src/hook_wmi.cpp
    src/ipc_server.cpp
    src/jvm_bridge.cpp
    src/peb_unlink.cpp
    src/platform_util.cpp
    src/runtime.cpp
)
target_link_libraries(Matrix.Native PRIVATE
    matrix_native_core
    minhook::minhook
    matrix_native_options
    advapi32
    oleaut32
    ws2_32
)
set_target_properties(Matrix.Native PROPERTIES
    OUTPUT_NAME "Matrix.Native"
    ENABLE_EXPORTS OFF
    WINDOWS_EXPORT_ALL_SYMBOLS OFF
)
