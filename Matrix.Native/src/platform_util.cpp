#include "matrix_native/platform_util.hpp"

#include <ws2tcpip.h>
#include <sddl.h>

#include <algorithm>
#include <array>
#include <cctype>
#include <cstring>
#include <cwctype>
#include <format>
#include <vector>

namespace matrix_native {

std::string WideToUtf8(std::wstring_view text) {
    if (text.empty()) {
        return {};
    }
    const int needed =
        ::WideCharToMultiByte(CP_UTF8, 0, text.data(), static_cast<int>(text.size()), nullptr, 0, nullptr, nullptr);
    if (needed <= 0) {
        return {};
    }
    std::string out(static_cast<std::size_t>(needed), '\0');
    ::WideCharToMultiByte(CP_UTF8, 0, text.data(), static_cast<int>(text.size()), out.data(), needed, nullptr, nullptr);
    return out;
}

std::wstring Utf8ToWide(std::string_view text) {
    if (text.empty()) {
        return {};
    }
    const int needed = ::MultiByteToWideChar(CP_UTF8, 0, text.data(), static_cast<int>(text.size()), nullptr, 0);
    if (needed <= 0) {
        return {};
    }
    std::wstring out(static_cast<std::size_t>(needed), L'\0');
    ::MultiByteToWideChar(CP_UTF8, 0, text.data(), static_cast<int>(text.size()), out.data(), needed);
    return out;
}

char AsciiLower(char ch) noexcept {
    return (ch >= 'A' && ch <= 'Z') ? static_cast<char>(ch + ('a' - 'A')) : ch;
}

std::string ToLowerAscii(std::string_view text) {
    std::string out(text);
    for (char& ch : out) {
        ch = AsciiLower(ch);
    }
    return out;
}

std::wstring ToLowerAscii(std::wstring_view text) {
    std::wstring out(text);
    for (wchar_t& ch : out) {
        if (ch >= L'A' && ch <= L'Z') {
            ch = static_cast<wchar_t>(ch + (L'a' - L'A'));
        }
    }
    return out;
}

bool EqualsIgnoreCaseAscii(std::string_view a, std::string_view b) noexcept {
    if (a.size() != b.size()) {
        return false;
    }
    for (std::size_t i = 0; i < a.size(); ++i) {
        if (AsciiLower(a[i]) != AsciiLower(b[i])) {
            return false;
        }
    }
    return true;
}

bool EqualsIgnoreCaseAscii(std::wstring_view a, std::wstring_view b) noexcept {
    if (a.size() != b.size()) {
        return false;
    }
    for (std::size_t i = 0; i < a.size(); ++i) {
        wchar_t ca = a[i];
        wchar_t cb = b[i];
        if (ca >= L'A' && ca <= L'Z')
            ca = static_cast<wchar_t>(ca + (L'a' - L'A'));
        if (cb >= L'A' && cb <= L'Z')
            cb = static_cast<wchar_t>(cb + (L'a' - L'A'));
        if (ca != cb) {
            return false;
        }
    }
    return true;
}

bool EndsWithIgnoreCaseAscii(std::string_view text, std::string_view suffix) noexcept {
    if (suffix.size() > text.size()) {
        return false;
    }
    return EqualsIgnoreCaseAscii(text.substr(text.size() - suffix.size()), suffix);
}

bool EndsWithIgnoreCaseAscii(std::wstring_view text, std::wstring_view suffix) noexcept {
    if (suffix.size() > text.size()) {
        return false;
    }
    return EqualsIgnoreCaseAscii(text.substr(text.size() - suffix.size()), suffix);
}

bool ContainsIgnoreCaseAscii(std::string_view text, std::string_view needle) noexcept {
    if (needle.empty()) {
        return true;
    }
    if (needle.size() > text.size()) {
        return false;
    }
    for (std::size_t i = 0; i + needle.size() <= text.size(); ++i) {
        bool match = true;
        for (std::size_t j = 0; j < needle.size(); ++j) {
            if (AsciiLower(text[i + j]) != AsciiLower(needle[j])) {
                match = false;
                break;
            }
        }
        if (match) {
            return true;
        }
    }
    return false;
}

std::wstring GetCurrentUserSidString() {
    HANDLE token = nullptr;
    if (!::OpenProcessToken(::GetCurrentProcess(), TOKEN_QUERY, &token)) {
        return {};
    }
    HandleCloser token_guard(token);

    DWORD needed = 0;
    (void)::GetTokenInformation(token, TokenUser, nullptr, 0, &needed);
    if (needed == 0) {
        return {};
    }
    std::vector<std::uint8_t> buffer(needed);
    if (!::GetTokenInformation(token, TokenUser, buffer.data(), needed, &needed)) {
        return {};
    }
    const auto* user = reinterpret_cast<const TOKEN_USER*>(buffer.data());
    LPWSTR sid_text = nullptr;
    if (!::ConvertSidToStringSidW(user->User.Sid, &sid_text) || sid_text == nullptr) {
        return {};
    }
    std::wstring result(sid_text);
    ::LocalFree(sid_text);
    return result;
}

std::wstring GetModuleFilePath(HMODULE module) {
    std::wstring path(MAX_PATH, L'\0');
    for (;;) {
        const DWORD len = ::GetModuleFileNameW(module, path.data(), static_cast<DWORD>(path.size()));
        if (len == 0) {
            return {};
        }
        if (len < path.size()) {
            path.resize(len);
            return path;
        }
        if (path.size() >= 32768) {
            return {};
        }
        path.resize(path.size() * 2);
    }
}

std::wstring GetModuleDirectoryPath(HMODULE module) {
    const std::wstring path = GetModuleFilePath(module);
    if (path.empty()) {
        return {};
    }
    const std::size_t sep = path.find_last_of(L"\\/");
    return sep == std::wstring::npos ? std::wstring{} : path.substr(0, sep);
}

std::wstring GetProcessExecutablePath(HANDLE process) {
    std::wstring path(MAX_PATH, L'\0');
    for (;;) {
        DWORD len = static_cast<DWORD>(path.size());
        if (!::QueryFullProcessImageNameW(process, 0, path.data(), &len)) {
            return {};
        }
        if (len < path.size()) {
            path.resize(len);
            return path;
        }
        if (path.size() >= 32768) {
            return {};
        }
        path.resize(path.size() * 2);
    }
}

std::string GetModuleBaseNameA(HMODULE module) {
    const std::wstring path = GetModuleFilePath(module);
    if (path.empty()) {
        return {};
    }
    const std::size_t sep = path.find_last_of(L"\\/");
    const std::wstring_view base =
        sep == std::wstring::npos ? std::wstring_view(path) : std::wstring_view(path).substr(sep + 1);
    return WideToUtf8(base);
}

bool PinModuleContainingAddress(void* address) noexcept {
    if (address == nullptr) {
        return false;
    }
    HMODULE mod = nullptr;
    return ::GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_PIN | GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS,
                                reinterpret_cast<LPCWSTR>(address), &mod) != FALSE;
}

std::wstring NormalizePathNoLower(std::wstring_view path) {
    std::wstring out(path);
    for (wchar_t& ch : out) {
        if (ch == L'/') {
            ch = L'\\';
        }
    }

    auto strip_prefix = [&out](std::wstring_view prefix) {
        if (out.size() >= prefix.size() && std::equal(prefix.begin(), prefix.end(), out.begin())) {
            out.erase(0, prefix.size());
            return true;
        }
        return false;
    };
    if (strip_prefix(L"\\\\?\\UNC\\")) {
        out.insert(0, L"\\\\");
    } else if (strip_prefix(L"\\\\?\\") || strip_prefix(L"\\??\\")) {
    }

    while (out.size() > 1 && out.back() == L'\\') {
        out.pop_back();
    }

    std::wstring collapsed;
    collapsed.reserve(out.size());
    for (std::size_t i = 0; i < out.size(); ++i) {
        if (out[i] == L'\\' && !collapsed.empty() && collapsed.back() == L'\\' && !(collapsed.size() == 1 && i <= 1)) {
            continue;
        }
        collapsed.push_back(out[i]);
    }
    return collapsed;
}

std::wstring NormalizePathForCompare(std::wstring_view path) {
    std::wstring out = NormalizePathNoLower(path);
    for (wchar_t& ch : out) {
        if (ch >= L'A' && ch <= L'Z') {
            ch = static_cast<wchar_t>(ch + (L'a' - L'A'));
        }
    }
    return out;
}

uint32_t ParseIpv4Octets(std::string_view text, uint8_t out[4]) noexcept {
    if (out == nullptr) {
        return 0;
    }
    IN_ADDR addr{};
    const std::string copy(text);
    if (::InetPtonA(AF_INET, copy.c_str(), &addr) != 1) {
        return 0;
    }
    out[0] = addr.S_un.S_un_b.s_b1;
    out[1] = addr.S_un.S_un_b.s_b2;
    out[2] = addr.S_un.S_un_b.s_b3;
    out[3] = addr.S_un.S_un_b.s_b4;
    return 4;
}

bool ParseIpv6Bytes(std::string_view text, uint8_t out[16]) noexcept {
    if (out == nullptr) {
        return false;
    }
    IN6_ADDR addr{};
    const std::string copy(text);
    if (::InetPtonA(AF_INET6, copy.c_str(), &addr) != 1) {
        return false;
    }
    std::memcpy(out, addr.u.Byte, 16);
    return true;
}

bool ParseMacAddress(std::string_view text, uint8_t out[6]) noexcept {
    if (out == nullptr) {
        return false;
    }
    const char sep = text.size() >= 3 ? text[2] : '\0';
    if ((sep != ':' && sep != '-') || text.size() != 17) {
        return false;
    }
    auto nibble = [](char ch) -> int {
        if (ch >= '0' && ch <= '9')
            return ch - '0';
        if (ch >= 'a' && ch <= 'f')
            return ch - 'a' + 10;
        if (ch >= 'A' && ch <= 'F')
            return ch - 'A' + 10;
        return -1;
    };
    for (int i = 0; i < 6; ++i) {
        const int hi = nibble(text[static_cast<std::size_t>(i * 3)]);
        const int lo = nibble(text[static_cast<std::size_t>(i * 3 + 1)]);
        if (hi < 0 || lo < 0) {
            return false;
        }
        out[i] = static_cast<uint8_t>((hi << 4) | lo);
    }
    return true;
}

}
