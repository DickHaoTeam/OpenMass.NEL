#pragma once

#include <windows.h>

#include <cstdint>
#include <string>
#include <string_view>

namespace matrix_native {

[[nodiscard]] std::string WideToUtf8(std::wstring_view text);
[[nodiscard]] std::wstring Utf8ToWide(std::string_view text);

[[nodiscard]] char AsciiLower(char ch) noexcept;
[[nodiscard]] std::string ToLowerAscii(std::string_view text);
[[nodiscard]] std::wstring ToLowerAscii(std::wstring_view text);
[[nodiscard]] bool EqualsIgnoreCaseAscii(std::string_view a, std::string_view b) noexcept;
[[nodiscard]] bool EqualsIgnoreCaseAscii(std::wstring_view a, std::wstring_view b) noexcept;
[[nodiscard]] bool EndsWithIgnoreCaseAscii(std::string_view text, std::string_view suffix) noexcept;
[[nodiscard]] bool EndsWithIgnoreCaseAscii(std::wstring_view text, std::wstring_view suffix) noexcept;
[[nodiscard]] bool ContainsIgnoreCaseAscii(std::string_view text, std::string_view needle) noexcept;

[[nodiscard]] std::wstring GetCurrentUserSidString();
[[nodiscard]] std::wstring GetModuleFilePath(HMODULE module);
[[nodiscard]] std::wstring GetModuleDirectoryPath(HMODULE module);
[[nodiscard]] std::wstring GetProcessExecutablePath(HANDLE process);
[[nodiscard]] std::string GetModuleBaseNameA(HMODULE module);

[[nodiscard]] bool PinModuleContainingAddress(void* address) noexcept;

[[nodiscard]] std::wstring NormalizePathForCompare(std::wstring_view path);
[[nodiscard]] std::wstring NormalizePathNoLower(std::wstring_view path);

[[nodiscard]] uint32_t ParseIpv4Octets(std::string_view text, uint8_t out[4]) noexcept;
[[nodiscard]] bool ParseIpv6Bytes(std::string_view text, uint8_t out[16]) noexcept;
[[nodiscard]] bool ParseMacAddress(std::string_view text, uint8_t out[6]) noexcept;

struct HandleCloser {
    HANDLE handle = nullptr;
    HandleCloser() = default;
    explicit HandleCloser(HANDLE h) : handle(h) {
    }
    ~HandleCloser() {
        if (handle != nullptr && handle != INVALID_HANDLE_VALUE) {
            ::CloseHandle(handle);
        }
    }
    HandleCloser(const HandleCloser&) = delete;
    HandleCloser& operator=(const HandleCloser&) = delete;
    HandleCloser(HandleCloser&& other) noexcept : handle(other.handle) {
        other.handle = nullptr;
    }
    HandleCloser& operator=(HandleCloser&& other) noexcept {
        if (this != &other) {
            if (handle != nullptr && handle != INVALID_HANDLE_VALUE) {
                ::CloseHandle(handle);
            }
            handle = other.handle;
            other.handle = nullptr;
        }
        return *this;
    }
};

}
