# Dependencies

No third-party source is vendored. Required dependencies are resolved automatically by CMake via `find_package`, then `FetchContent`:

- `nlohmann/json` (`3.11.3`): `https://github.com/nlohmann/json/releases/download/v3.11.3/json.tar.xz`
- `MinHook` (`6c159f4e551edaff1bc00b4dd267fa53bfabca74`): `https://github.com/TsudaKageyu/minhook.git`

## vcpkg

```powershell
vcpkg install nlohmann-json:x64-windows minhook:x64-windows
cmake -S . -B build -DCMAKE_TOOLCHAIN_FILE="<vcpkg>\scripts\buildsystems\vcpkg.cmake" -DVCPKG_TARGET_TRIPLET=x64-windows
```

## Offline

```powershell
cmake -S . -B build `
    -DFETCHCONTENT_SOURCE_DIR_NLOHMANN_JSON="<nlohmann-json-root>" `
    -DFETCHCONTENT_SOURCE_DIR_MINHOOK="<minhook-root>"
```

`<nlohmann-json-root>` must contain `single_include/nlohmann/json.hpp` or `include/nlohmann/json.hpp`. `<minhook-root>` must contain `include/MinHook.h` and `src/{buffer.c,hook.c,trampoline.c,hde/hde64.c}`.
