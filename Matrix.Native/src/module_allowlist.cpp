#include "matrix_native/module_allowlist.hpp"

#include <algorithm>
#include <iterator>

namespace matrix_native {

namespace {

constexpr std::wstring_view kAllowedModules[] = {
    L"ADVAPI32.dll",
    L"bcryptPrimitives.dll",
    L"dhcpcsvc.DLL",
    L"dxcore.dll",
    L"GLU32.dll",
    L"gpapi.dll",
    L"icm32.dll",
    L"jna8571690747011720124.dll",
    L"msvcrt.dll",
    L"netutils.dll",
    L"nio.dll",
    L"nvgpucomp64.dll",
    L"nvspcap64.dll",
    L"perfdisk.dll",
    L"PROPSYS.dll",
    L"SETUPAPI.DLL",
    L"VCRUNTIME140.dll",
    L"VERSION.dll",
    L"webio.dll",
    L"wintypes.dll",
    L"Wldp.dll",
    L"WMICLNT.dll",
    L"xinput1_4.dll",
    L"amsi.dll",
    L"api-ms-win-crt-utility-l1-1-1.dll",
    L"apphelp.dll",
    L"AUDIOSES.DLL",
    L"awt.dll",
    L"bcrypt.dll",
    L"cfgmgr32.dll",
    L"clbcatq.dll",
    L"ColorAdapterClient.dll",
    L"combase.dll",
    L"COMCTL32.dll",
    L"CoreMessaging.dll",
    L"CoreUIComponents.dll",
    L"CRYPT32.dll",
    L"CRYPTBASE.dll",
    L"cryptnet.dll",
    L"CRYPTSP.dll",
    L"dbgcore.DLL",
    L"DBGHELP.DLL",
    L"DEVOBJ.dll",
    L"dhcpcsvc6.DLL",
    L"dinput8.dll",
    L"DNSAPI.dll",
    L"drvstore.dll",
    L"dwmapi.dll",
    L"fastprox.dll",
    L"fwpuclnt.dll",
    L"GDI32.dll",
    L"gdi32full.dll",
    L"glfw.dll",
    L"iertutil.dll",
    L"imagehlp.dll",
    L"IMM32.DLL",
    L"inputhost.dll",
    L"IPHLPAPI.DLL",
    L"java.dll",
    L"javaw.exe",
    L"jemalloc.dll",
    L"jimage.dll",
    L"jli.dll",
    L"jsvml.dll",
    L"jvm.dll",
    L"kernel.appcore.dll",
    L"KERNEL32.DLL",
    L"KERNELBASE.dll",
    L"libenvsdk.dll",
    L"lwjgl.dll",
    L"lwjgl_opengl.dll",
    L"lwjgl_stb.dll",
    L"management.dll",
    L"management_ext.dll",
    L"MaxHook.dll",
    L"MMDevApi.dll",
    L"MSACM32.dll",
    L"MSASN1.dll",
    L"mscms.dll",
    L"MSCTF.dll",
    L"msdmo.dll",
    L"msvcp_win.dll",
    L"msvcp140.dll",
    L"mswsock.dll",
    L"napinsp.dll",
    L"ncrypt.dll",
    L"net.dll",
    L"NLAapi.dll",
    L"Normaliz.dll",
    L"NSI.dll",
    L"NTASN1.dll",
    L"ntdll.dll",
    L"ntmarta.dll",
    L"nvoglv64.dll",
    L"Ole32.dll",
    L"OLEAUT32.dll",
    L"OpenAL.dll",
    L"opengl32.dll",
    L"Pdh.dll",
    L"perfos.dll",
    L"pnrpnsp.dll",
    L"powrprof.dll",
    L"profapi.dll",
    L"PSAPI.DLL",
    L"rasadhlp.dll",
    L"resourcepolicyclient.dll",
    L"RPCRT4.dll",
    L"rsaenh.dll",
    L"sapi.dll",
    L"schannel.DLL",
    L"sechost.dll",
    L"SHCORE.dll",
    L"SHELL32.dll",
    L"shlwapi.dll",
    L"srvcli.dll",
    L"SspiCli.dll",
    L"sunmscapi.dll",
    L"textinputframework.dll",
    L"ucrtbase.dll",
    L"UMPDC.dll",
    L"urlmon.dll",
    L"USER32.dll",
    L"USERENV.dll",
    L"uxtheme.dll",
    L"vcruntime140_1.dll",
    L"verify.dll",
    L"wbemcomn.dll",
    L"wbemprox.dll",
    L"wbemsvc.dll",
    L"win32u.dll",
    L"windows.storage.dll",
    L"WINHTTP.dll",
    L"WINMM.dll",
    L"winmmbase.dll",
    L"WINNSI.DLL",
    L"winrnr.dll",
    L"WINSTA.dll",
    L"Wintrust.dll",
    L"WS2_32.dll",
    L"wshbth.dll",
    L"wshunix.dll",
    L"WSOCK32.dll",
    L"WTSAPI32.dll",
    L"zip.dll",
};

static_assert(std::size(kAllowedModules) == 144);

constexpr wchar_t ToLowerAscii(wchar_t ch) noexcept {
    return (ch >= L'A' && ch <= L'Z') ? static_cast<wchar_t>(ch + (L'a' - L'A')) : ch;
}

constexpr bool EqualsIgnoreCaseAscii(std::wstring_view a, std::wstring_view b) noexcept {
    if (a.size() != b.size()) {
        return false;
    }
    for (std::size_t i = 0; i < a.size(); ++i) {
        if (ToLowerAscii(a[i]) != ToLowerAscii(b[i])) {
            return false;
        }
    }
    return true;
}

}

std::span<const std::wstring_view> GetAllowedModuleNames() noexcept {
    return kAllowedModules;
}

bool IsAllowedModuleName(std::wstring_view base_name) noexcept {
    if (base_name.empty()) {
        return false;
    }
    return std::ranges::any_of(
        kAllowedModules, [base_name](std::wstring_view entry) { return EqualsIgnoreCaseAscii(base_name, entry); });
}

}
