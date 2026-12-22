#include "matrix_native/spoof_hooks.hpp"

#include <format>

namespace matrix_native {

namespace {

RuntimeState* g_state = nullptr;
using GlGetStringFn = const unsigned char*(APIENTRY*)(unsigned int);
using WglGetProcAddressFn = PROC(WINAPI*)(LPCSTR);
GlGetStringFn g_orig_gl_get_string = nullptr;
WglGetProcAddressFn g_orig_wgl_get_proc = nullptr;

constexpr unsigned kGlVendor = 0x1F00;
constexpr unsigned kGlRenderer = 0x1F01;

const unsigned char* APIENTRY GlGetStringDetour(unsigned int name) {
    if (g_state != nullptr && g_state->profile.loaded) {
        if (name == kGlRenderer && !g_state->profile.gpu_name.empty()) {
            return reinterpret_cast<const unsigned char*>(g_state->profile.gpu_name.c_str());
        }
        if (name == kGlVendor && !g_state->profile.gpu_vendor.empty()) {
            return reinterpret_cast<const unsigned char*>(g_state->profile.gpu_vendor.c_str());
        }
    }
    return g_orig_gl_get_string != nullptr ? g_orig_gl_get_string(name) : nullptr;
}

PROC WINAPI WglGetProcAddressDetour(LPCSTR name) {
    if (name != nullptr && ::lstrcmpiA(name, "glGetString") == 0) {
        return reinterpret_cast<PROC>(&GlGetStringDetour);
    }
    return g_orig_wgl_get_proc != nullptr ? g_orig_wgl_get_proc(name) : nullptr;
}

}

bool InstallGpuHooks(RuntimeState& state) {
    g_state = &state;
    HMODULE gl = ::LoadLibraryW(L"opengl32.dll");
    if (gl == nullptr) {
        state.logger.WriteLine("ERROR", std::format("GPU hook failed stage=load-opengl32 error={}", ::GetLastError()));
        return false;
    }
    (void)state.hooks.PinModule(gl);

    void* target = nullptr;
    if (!state.hooks.CreateAndEnableHookApi(L"opengl32.dll", "glGetString", reinterpret_cast<void*>(&GlGetStringDetour),
                                            reinterpret_cast<void**>(&g_orig_gl_get_string), &target)) {
        state.logger.WriteLine("ERROR", std::format("GPU hook failed stage=glGetString target={}",
                                                    static_cast<void*>(::GetProcAddress(gl, "glGetString"))));
        return false;
    }
    void* wgl_target = nullptr;
    if (!state.hooks.CreateAndEnableHookApi(L"opengl32.dll", "wglGetProcAddress",
                                            reinterpret_cast<void*>(&WglGetProcAddressDetour),
                                            reinterpret_cast<void**>(&g_orig_wgl_get_proc), &wgl_target)) {
        state.logger.WriteLine("ERROR", std::format("GPU hook failed stage=wglGetProcAddress target={}",
                                                    static_cast<void*>(::GetProcAddress(gl, "wglGetProcAddress"))));
        return false;
    }
    state.logger.WriteLine("INFO", "GPU hooks ready");
    return true;
}

}
