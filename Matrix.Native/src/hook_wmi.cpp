#include "matrix_native/spoof_hooks.hpp"

#include "matrix_native/config.hpp"
#include "matrix_native/platform_util.hpp"

#include <objbase.h>
#include <oleauto.h>

#include <algorithm>
#include <cstring>
#include <format>
#include <mutex>
#include <string>
#include <unordered_map>

namespace matrix_native {

namespace {

RuntimeState* g_state = nullptr;

using CoInitializeFn = HRESULT(STDAPICALLTYPE*)(LPVOID);
using CoInitializeExFn = HRESULT(STDAPICALLTYPE*)(LPVOID, DWORD);
using CoCreateInstanceFn = HRESULT(STDAPICALLTYPE*)(const CLSID*, IUnknown*, DWORD, const IID*, void**);

CoInitializeFn g_orig_co_initialize = nullptr;
CoInitializeExFn g_orig_co_initialize_ex = nullptr;
CoCreateInstanceFn g_orig_co_create_instance = nullptr;

using ConnectServerFn = HRESULT(STDMETHODCALLTYPE*)(void*, const wchar_t*, const wchar_t*, const wchar_t*,
                                                    const wchar_t*, long, const wchar_t*, void*, void**);
using OpenNamespaceFn = HRESULT(STDMETHODCALLTYPE*)(void*, const wchar_t*, long, void*, void**, void**);
using GetObjectFn = HRESULT(STDMETHODCALLTYPE*)(void*, const wchar_t*, long, void*, void**, void**);
using CreateEnumFn = HRESULT(STDMETHODCALLTYPE*)(void*, const wchar_t*, long, void*, void**);
using ExecQueryFn = HRESULT(STDMETHODCALLTYPE*)(void*, const wchar_t*, const wchar_t*, long, void*, void**);
using EnumNextFn = HRESULT(STDMETHODCALLTYPE*)(void*, long, ULONG, void**, ULONG*);
using EnumReleaseFn = ULONG(STDMETHODCALLTYPE*)(void*);
using ClassGetFn = HRESULT(STDMETHODCALLTYPE*)(void*, const wchar_t*, long, VARIANT*, long*, long*);

ConnectServerFn g_orig_connect_server = nullptr;
OpenNamespaceFn g_orig_open_namespace = nullptr;
GetObjectFn g_orig_get_object = nullptr;
CreateEnumFn g_orig_create_class_enum = nullptr;
CreateEnumFn g_orig_create_instance_enum = nullptr;
ExecQueryFn g_orig_exec_query = nullptr;
ExecQueryFn g_orig_exec_notification_query = nullptr;
EnumNextFn g_orig_enum_next = nullptr;
EnumReleaseFn g_orig_enum_release = nullptr;
ClassGetFn g_orig_class_get = nullptr;

std::mutex g_vtable_mutex;
std::unordered_map<void*, void*> g_vtable_originals;
std::mutex g_memory_index_mutex;
std::unordered_map<void*, std::size_t> g_memory_indices;
std::size_t g_memory_counter = 0;

constexpr GUID kClsidWbemLocator = {0x4590f811, 0x1d3a, 0x11d0, {0x89, 0x1f, 0x00, 0xaa, 0x00, 0x4b, 0x2e, 0x24}};
constexpr GUID kIidIWbemLocator = {0xdc12a687, 0x737f, 0x11cf, {0x88, 0x4d, 0x00, 0xaa, 0x00, 0x4b, 0x2e, 0x24}};

bool GuidEquals(const GUID* value, const GUID& expected) noexcept {
    return value != nullptr && std::memcmp(value, &expected, sizeof(GUID)) == 0;
}

void** VtableOf(void* obj) noexcept {
    return obj != nullptr ? *reinterpret_cast<void***>(obj) : nullptr;
}

bool HookVtableSlot(void* obj, std::size_t index, void* detour, void** original_out, const char* name) {
    if (g_state == nullptr || obj == nullptr)
        return false;
    void** vtable = VtableOf(obj);
    if (vtable == nullptr || vtable[index] == nullptr)
        return false;
    void* target = vtable[index];

    std::scoped_lock lock(g_vtable_mutex);
    const auto it = g_vtable_originals.find(target);
    if (it != g_vtable_originals.end()) {
        if (original_out != nullptr)
            *original_out = it->second;
        return true;
    }
    void* original = nullptr;
    (void)PinModuleContainingAddress(target);
    if (!g_state->hooks.CreateAndEnableHook(target, detour, &original)) {
        g_state->logger.WriteLine("WARN", std::format("WMI dynamic hook failed name={} target={}", name, target));
        return false;
    }
    g_vtable_originals.emplace(target, original);
    if (original_out != nullptr)
        *original_out = original;
    g_state->logger.WriteLine("INFO", std::format("WMI dynamic hook ready name={} target={}", name, target));
    return true;
}

HRESULT STDMETHODCALLTYPE ConnectServerDetour(void* self, const wchar_t* network_resource, const wchar_t* user,
                                              const wchar_t* password, const wchar_t* locale, long security_flags,
                                              const wchar_t* authority, void* context, void** namespace_out);
HRESULT STDMETHODCALLTYPE OpenNamespaceDetour(void* self, const wchar_t* ns, long flags, void* ctx, void** working_ns,
                                              void** result);
HRESULT STDMETHODCALLTYPE GetObjectDetour(void* self, const wchar_t* path, long flags, void* ctx, void** object,
                                          void** call_result);
HRESULT STDMETHODCALLTYPE CreateClassEnumDetour(void* self, const wchar_t* superclass, long flags, void* ctx,
                                                void** enum_out);
HRESULT STDMETHODCALLTYPE CreateInstanceEnumDetour(void* self, const wchar_t* filter, long flags, void* ctx,
                                                   void** enum_out);
HRESULT STDMETHODCALLTYPE ExecQueryDetour(void* self, const wchar_t* language, const wchar_t* query, long flags,
                                          void* ctx, void** enum_out);
HRESULT STDMETHODCALLTYPE ExecNotificationQueryDetour(void* self, const wchar_t* language, const wchar_t* query,
                                                      long flags, void* ctx, void** enum_out);
HRESULT STDMETHODCALLTYPE EnumNextDetour(void* self, long timeout, ULONG count, void** objects, ULONG* returned);
ULONG STDMETHODCALLTYPE EnumReleaseDetour(void* self);
HRESULT STDMETHODCALLTYPE ClassGetDetour(void* self, const wchar_t* name, long flags, VARIANT* value, long* type,
                                         long* flavor);

void HookServicesObject(void* services);
void HookEnumObject(void* enum_obj);
void HookClassObject(void* class_obj);

void HookLocatorObject(void* locator) {
    (void)HookVtableSlot(locator, 3, reinterpret_cast<void*>(&ConnectServerDetour),
                         reinterpret_cast<void**>(&g_orig_connect_server), "IWbemLocator::ConnectServer");
}

void HookServicesObject(void* services) {
    (void)HookVtableSlot(services, 3, reinterpret_cast<void*>(&OpenNamespaceDetour),
                         reinterpret_cast<void**>(&g_orig_open_namespace), "IWbemServices::OpenNamespace");
    (void)HookVtableSlot(services, 6, reinterpret_cast<void*>(&GetObjectDetour),
                         reinterpret_cast<void**>(&g_orig_get_object), "IWbemServices::GetObject");
    (void)HookVtableSlot(services, 12, reinterpret_cast<void*>(&CreateClassEnumDetour),
                         reinterpret_cast<void**>(&g_orig_create_class_enum), "IWbemServices::CreateClassEnum");
    (void)HookVtableSlot(services, 18, reinterpret_cast<void*>(&CreateInstanceEnumDetour),
                         reinterpret_cast<void**>(&g_orig_create_instance_enum), "IWbemServices::CreateInstanceEnum");
    (void)HookVtableSlot(services, 20, reinterpret_cast<void*>(&ExecQueryDetour),
                         reinterpret_cast<void**>(&g_orig_exec_query), "IWbemServices::ExecQuery");
    (void)HookVtableSlot(services, 22, reinterpret_cast<void*>(&ExecNotificationQueryDetour),
                         reinterpret_cast<void**>(&g_orig_exec_notification_query),
                         "IWbemServices::ExecNotificationQuery");
}

void HookEnumObject(void* enum_obj) {
    (void)HookVtableSlot(enum_obj, 4, reinterpret_cast<void*>(&EnumNextDetour),
                         reinterpret_cast<void**>(&g_orig_enum_next), "IEnumWbemClassObject::Next");
    (void)HookVtableSlot(enum_obj, 2, reinterpret_cast<void*>(&EnumReleaseDetour),
                         reinterpret_cast<void**>(&g_orig_enum_release), "IEnumWbemClassObject::Release");
}

void HookClassObject(void* class_obj) {
    (void)HookVtableSlot(class_obj, 4, reinterpret_cast<void*>(&ClassGetDetour),
                         reinterpret_cast<void**>(&g_orig_class_get), "IWbemClassObject::Get");
}

bool OriginalGetString(void* self, const wchar_t* name, std::wstring& out) {
    if (g_orig_class_get == nullptr || self == nullptr || name == nullptr)
        return false;
    VARIANT var;
    VariantInit(&var);
    BSTR prop = SysAllocString(name);
    if (prop == nullptr)
        return false;
    const HRESULT hr = g_orig_class_get(self, prop, 0, &var, nullptr, nullptr);
    SysFreeString(prop);
    bool ok = false;
    if (SUCCEEDED(hr) && var.vt == VT_BSTR && var.bstrVal != nullptr) {
        out.assign(var.bstrVal, SysStringLen(var.bstrVal));
        ok = !out.empty();
    }
    VariantClear(&var);
    return ok;
}

std::size_t MemoryIndexForObject(void* self) {
    std::scoped_lock lock(g_memory_index_mutex);
    const auto it = g_memory_indices.find(self);
    if (it != g_memory_indices.end())
        return it->second;
    if (g_memory_indices.size() > 2048) {
        g_memory_indices.clear();
        g_memory_counter = 0;
    }
    const std::size_t idx = g_memory_counter++;
    g_memory_indices.emplace(self, idx);
    return idx;
}

bool ParsePhysicalDriveIndex(const std::wstring& text, std::size_t& out) {
    const std::wstring lower = ToLowerAscii(text);
    const std::wstring needle = L"physicaldrive";
    const std::size_t pos = lower.find(needle);
    if (pos == std::wstring::npos)
        return false;
    std::size_t p = pos + needle.size();
    std::size_t value = 0;
    bool digits = false;
    while (p < lower.size() && lower[p] >= L'0' && lower[p] <= L'9') {
        digits = true;
        value = value * 10 + static_cast<std::size_t>(lower[p] - L'0');
        if (value > 1024)
            return false;
        ++p;
    }
    if (!digits)
        return false;
    out = value;
    return true;
}

bool BuildWmiReplacement(void* self, const std::wstring& class_name, const std::wstring& property, std::wstring& out) {
    if (g_state == nullptr || !g_state->profile.loaded)
        return false;
    const HwidProfile& p = g_state->profile;
    auto assign_if = [&out](const std::string& value) -> bool {
        if (value.empty())
            return false;
        out = Utf8ToWide(value);
        return !out.empty();
    };
    auto eq = [](std::wstring_view a, std::wstring_view b) { return EqualsIgnoreCaseAscii(a, b); };

    if (eq(class_name, L"Win32_Processor")) {
        if (eq(property, L"ProcessorId"))
            return assign_if(p.processor_id);
        if (eq(property, L"Name") || eq(property, L"Caption"))
            return assign_if(p.processor_name);
        if (eq(property, L"Description"))
            return assign_if(p.processor_description);
        if (eq(property, L"Manufacturer"))
            return assign_if(p.processor_manufacturer);
        if (eq(property, L"SocketDesignation"))
            return assign_if(p.processor_socket);
        return false;
    }
    if (eq(class_name, L"Win32_BIOS")) {
        if (eq(property, L"Manufacturer"))
            return assign_if(p.bios_vendor);
        if (eq(property, L"SMBIOSBIOSVersion") || eq(property, L"Version"))
            return assign_if(p.bios_version);
        if (eq(property, L"ReleaseDate"))
            return assign_if(p.bios_release_date);
        return false;
    }
    if (eq(class_name, L"Win32_BaseBoard")) {
        if (eq(property, L"Manufacturer"))
            return assign_if(p.baseboard_manufacturer);
        if (eq(property, L"Product") || eq(property, L"Model"))
            return assign_if(p.baseboard_product);
        if (eq(property, L"SerialNumber"))
            return assign_if(p.baseboard_serial_number);
        if (eq(property, L"Version"))
            return assign_if(p.baseboard_version);
        return false;
    }
    if (eq(class_name, L"Win32_ComputerSystemProduct")) {
        if (eq(property, L"UUID"))
            return assign_if(p.system_uuid);
        if (eq(property, L"Vendor"))
            return assign_if(p.system_manufacturer);
        if (eq(property, L"Name"))
            return assign_if(p.system_product);
        if (eq(property, L"Version"))
            return assign_if(p.system_version);
        return false;
    }
    if (eq(class_name, L"Win32_ComputerSystem")) {
        if (eq(property, L"Manufacturer"))
            return assign_if(p.system_manufacturer);
        if (eq(property, L"Model"))
            return assign_if(p.system_product);
        if (eq(property, L"SystemSKUNumber"))
            return assign_if(p.system_sku);
        return false;
    }
    if (eq(class_name, L"Win32_VideoController")) {
        if (eq(property, L"Name"))
            return assign_if(p.gpu_name);
        if (eq(property, L"AdapterCompatibility"))
            return assign_if(p.gpu_vendor);
        if (eq(property, L"PNPDeviceID"))
            return assign_if(std::string(config::kDefaultGpuPnpId));
        if (eq(property, L"DriverVersion"))
            return assign_if(std::string(config::kDefaultGpuDriverVer));
        return false;
    }
    if (eq(class_name, L"Win32_PhysicalMemory")) {
        std::wstring locator;
        std::size_t idx = 0;
        bool matched = false;
        if (OriginalGetString(self, L"DeviceLocator", locator)) {
            for (std::size_t i = 0; i < p.memory_devices.size(); ++i) {
                if (EqualsIgnoreCaseAscii(Utf8ToWide(p.memory_devices[i].device_locator), locator)) {
                    idx = i;
                    matched = true;
                    break;
                }
            }
        }
        if (!matched)
            idx = MemoryIndexForObject(self);
        if (idx >= p.memory_devices.size())
            return false;
        const MemoryDeviceProfileEntry& e = p.memory_devices[idx];
        if (eq(property, L"BankLabel") || eq(property, L"BankLocator"))
            return assign_if(e.bank_locator);
        if (eq(property, L"DeviceLocator"))
            return assign_if(e.device_locator);
        if (eq(property, L"Manufacturer"))
            return assign_if(e.manufacturer);
        if (eq(property, L"PartNumber"))
            return assign_if(e.part_number);
        if (eq(property, L"SerialNumber"))
            return assign_if(e.serial_number);
        return false;
    }
    if (eq(class_name, L"Win32_DiskDrive")) {
        std::wstring binding;
        std::size_t idx = 0;
        bool matched = false;
        if (OriginalGetString(self, L"DeviceID", binding) && ParsePhysicalDriveIndex(binding, idx)) {
            matched = true;
        } else if (OriginalGetString(self, L"__RELPATH", binding) && ParsePhysicalDriveIndex(binding, idx)) {
            matched = true;
        } else if (OriginalGetString(self, L"Name", binding) && ParsePhysicalDriveIndex(binding, idx)) {
            matched = true;
        }
        if (!matched) {
            if (g_state != nullptr) {
                g_state->logger.WriteLine(
                    "WARN",
                    std::format("WMI disk binding unavailable reason=no-original-index-path-or-name object={}", self));
            }
            return false;
        }
        if (idx >= p.disks.size())
            return false;
        const DiskProfileEntry& e = p.disks[idx];
        if (eq(property, L"SerialNumber"))
            return assign_if(e.serial_number);
        if (eq(property, L"DeviceID"))
            return assign_if(e.device_id);
        if (eq(property, L"Model") || eq(property, L"Name"))
            return assign_if(e.model);
        return false;
    }
    return false;
}

HRESULT STDMETHODCALLTYPE ConnectServerDetour(void* self, const wchar_t* network_resource, const wchar_t* user,
                                              const wchar_t* password, const wchar_t* locale, long security_flags,
                                              const wchar_t* authority, void* context, void** namespace_out) {
    if (g_orig_connect_server == nullptr)
        return E_FAIL;
    const HRESULT hr = g_orig_connect_server(self, network_resource, user, password, locale, security_flags, authority,
                                             context, namespace_out);
    if (SUCCEEDED(hr) && namespace_out != nullptr && *namespace_out != nullptr) {
        HookServicesObject(*namespace_out);
    }
    return hr;
}

HRESULT STDMETHODCALLTYPE OpenNamespaceDetour(void* self, const wchar_t* ns, long flags, void* ctx, void** working_ns,
                                              void** result) {
    const HRESULT hr = g_orig_open_namespace(self, ns, flags, ctx, working_ns, result);
    if (SUCCEEDED(hr)) {
        if (working_ns != nullptr && *working_ns != nullptr)
            HookServicesObject(*working_ns);
        if (result != nullptr && *result != nullptr)
            HookServicesObject(*result);
    }
    return hr;
}

HRESULT STDMETHODCALLTYPE GetObjectDetour(void* self, const wchar_t* path, long flags, void* ctx, void** object,
                                          void** call_result) {
    const HRESULT hr = g_orig_get_object(self, path, flags, ctx, object, call_result);
    if (SUCCEEDED(hr) && object != nullptr && *object != nullptr) {
        HookClassObject(*object);
    }
    return hr;
}

HRESULT STDMETHODCALLTYPE CreateClassEnumDetour(void* self, const wchar_t* superclass, long flags, void* ctx,
                                                void** enum_out) {
    const HRESULT hr = g_orig_create_class_enum(self, superclass, flags, ctx, enum_out);
    if (SUCCEEDED(hr) && enum_out != nullptr && *enum_out != nullptr)
        HookEnumObject(*enum_out);
    return hr;
}

HRESULT STDMETHODCALLTYPE CreateInstanceEnumDetour(void* self, const wchar_t* filter, long flags, void* ctx,
                                                   void** enum_out) {
    const HRESULT hr = g_orig_create_instance_enum(self, filter, flags, ctx, enum_out);
    if (SUCCEEDED(hr) && enum_out != nullptr && *enum_out != nullptr)
        HookEnumObject(*enum_out);
    return hr;
}

HRESULT STDMETHODCALLTYPE ExecQueryDetour(void* self, const wchar_t* language, const wchar_t* query, long flags,
                                          void* ctx, void** enum_out) {
    const HRESULT hr = g_orig_exec_query(self, language, query, flags, ctx, enum_out);
    if (SUCCEEDED(hr) && enum_out != nullptr && *enum_out != nullptr)
        HookEnumObject(*enum_out);
    return hr;
}

HRESULT STDMETHODCALLTYPE ExecNotificationQueryDetour(void* self, const wchar_t* language, const wchar_t* query,
                                                      long flags, void* ctx, void** enum_out) {
    const HRESULT hr = g_orig_exec_notification_query(self, language, query, flags, ctx, enum_out);
    if (SUCCEEDED(hr) && enum_out != nullptr && *enum_out != nullptr)
        HookEnumObject(*enum_out);
    return hr;
}

HRESULT STDMETHODCALLTYPE EnumNextDetour(void* self, long timeout, ULONG count, void** objects, ULONG* returned) {
    const HRESULT hr = g_orig_enum_next(self, timeout, count, objects, returned);
    if (SUCCEEDED(hr) && objects != nullptr && returned != nullptr) {
        const ULONG n = std::min(*returned, count);
        for (ULONG i = 0; i < n; ++i) {
            if (objects[i] != nullptr)
                HookClassObject(objects[i]);
        }
    }
    return hr;
}

ULONG STDMETHODCALLTYPE EnumReleaseDetour(void* self) {
    return g_orig_enum_release != nullptr ? g_orig_enum_release(self) : 0;
}

HRESULT STDMETHODCALLTYPE ClassGetDetour(void* self, const wchar_t* name, long flags, VARIANT* value, long* type,
                                         long* flavor) {
    const HRESULT hr = g_orig_class_get(self, name, flags, value, type, flavor);
    if (FAILED(hr) || self == nullptr || name == nullptr || value == nullptr || g_state == nullptr ||
        !g_state->profile.loaded) {
        return hr;
    }
    const std::wstring property(name);
    if (EqualsIgnoreCaseAscii(property, std::wstring_view(L"__CLASS"))) {
        return hr;
    }
    std::wstring class_name;
    if (!OriginalGetString(self, L"__CLASS", class_name)) {
        return hr;
    }
    std::wstring replacement;
    if (!BuildWmiReplacement(self, class_name, property, replacement)) {
        return hr;
    }
    if (value->vt == VT_BSTR) {
        if (value->bstrVal != nullptr)
            SysFreeString(value->bstrVal);
    } else if (value->vt != VT_EMPTY && value->vt != VT_NULL) {
        g_state->logger.WriteLine("WARN", std::format("WMI numeric replacement skipped class={} property={} vt={}",
                                                      WideToUtf8(class_name), WideToUtf8(property),
                                                      static_cast<unsigned>(value->vt)));
        return hr;
    }
    const BSTR allocated = SysAllocStringLen(replacement.data(), static_cast<UINT>(replacement.size()));
    if (allocated == nullptr) {
        return E_OUTOFMEMORY;
    }
    value->vt = VT_BSTR;
    value->bstrVal = allocated;
    return hr;
}

HRESULT STDAPICALLTYPE CoInitializeDetour(LPVOID reserved) {
    return g_orig_co_initialize(reserved);
}

HRESULT STDAPICALLTYPE CoInitializeExDetour(LPVOID reserved, DWORD coinit) {
    return g_orig_co_initialize_ex(reserved, coinit);
}

HRESULT STDAPICALLTYPE CoCreateInstanceDetour(const CLSID* clsid, IUnknown* outer, DWORD clsctx, const IID* iid,
                                              void** ppv) {
    const HRESULT hr = g_orig_co_create_instance(clsid, outer, clsctx, iid, ppv);
    if (SUCCEEDED(hr) && ppv != nullptr && *ppv != nullptr &&
        (GuidEquals(clsid, kClsidWbemLocator) || GuidEquals(iid, kIidIWbemLocator))) {
        HookLocatorObject(*ppv);
    }
    return hr;
}

bool HookApi(RuntimeState& state, const char* name, void* detour, void** original) {
    if (!state.hooks.CreateAndEnableHookApi(L"ole32.dll", name, detour, original)) {
        state.logger.WriteLine("ERROR", std::format("WMI static hook failed export={}", name));
        return false;
    }
    return true;
}

}

bool InstallWmiHooks(RuntimeState& state) {
    g_state = &state;
    HMODULE ole32 = ::LoadLibraryW(L"ole32.dll");
    if (ole32 == nullptr) {
        state.logger.WriteLine("ERROR",
                               std::format("WMI static hook failed stage=load-ole32 error={}", ::GetLastError()));
        return false;
    }
    (void)state.hooks.PinModule(ole32);
    bool ok = true;
    ok &= HookApi(state, "CoInitialize", reinterpret_cast<void*>(&CoInitializeDetour),
                  reinterpret_cast<void**>(&g_orig_co_initialize));
    ok &= HookApi(state, "CoInitializeEx", reinterpret_cast<void*>(&CoInitializeExDetour),
                  reinterpret_cast<void**>(&g_orig_co_initialize_ex));
    ok &= HookApi(state, "CoCreateInstance", reinterpret_cast<void*>(&CoCreateInstanceDetour),
                  reinterpret_cast<void**>(&g_orig_co_create_instance));
    if (ok) {
        state.logger.WriteLine("INFO",
                               std::format("WMI hooks ready CoInitialize={} CoInitializeEx={} "
                                           "CoCreateInstance={}",
                                           reinterpret_cast<void*>(::GetProcAddress(ole32, "CoInitialize")),
                                           reinterpret_cast<void*>(::GetProcAddress(ole32, "CoInitializeEx")),
                                           reinterpret_cast<void*>(::GetProcAddress(ole32, "CoCreateInstance"))));
    }
    return ok;
}

}
