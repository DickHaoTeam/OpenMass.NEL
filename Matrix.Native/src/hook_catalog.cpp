#include "matrix_native/hook_catalog.hpp"

namespace matrix_native {

namespace {

constexpr HookSpec kHookCatalog[] = {

    {"02_gpu_hook", "opengl32.dll", "glGetString", "MinHook inline", "Spoof GL_RENDERER"},
    {"02_gpu_hook", "opengl32.dll", "wglGetProcAddress", "MinHook inline", "Intercept dynamic glGetString resolution"},

    {"03_adapter_hook", "iphlpapi.dll", "GetAdaptersAddresses", "MinHook inline",
     "Spoof adapter name, description, index, MAC, IPv4, IPv6"},
    {"03_adapter_hook", "net.dll", "Java_java_net_NetworkInterface_getAll", "MinHook inline",
     "Return spoofed NetworkInterface[]"},
    {"03_adapter_hook", "net.dll", "Java_java_net_NetworkInterface_getByName0", "MinHook inline",
     "Return spoofed NetworkInterface by name"},
    {"03_adapter_hook", "net.dll", "Java_java_net_NetworkInterface_getByIndex0", "MinHook inline",
     "Return spoofed NetworkInterface by index"},
    {"03_adapter_hook", "net.dll", "Java_java_net_NetworkInterface_getByInetAddress0", "MinHook inline",
     "Return spoofed NetworkInterface by address"},
    {"03_adapter_hook", "net.dll", "Java_java_net_NetworkInterface_getMacAddr0", "MinHook inline",
     "Return spoofed MAC byte[]"},
    {"03_adapter_hook", "net.dll", "Java_java_net_NetworkInterface_boundInetAddress0", "MinHook inline",
     "Return spoofed bound InetAddress"},

    {"04_registry_hook", "advapi32.dll", "RegOpenKeyW", "MinHook inline", "Track opened registry keys"},
    {"04_registry_hook", "advapi32.dll", "RegOpenKeyA", "MinHook inline", "Track opened registry keys (ANSI)"},
    {"04_registry_hook", "advapi32.dll", "RegCreateKeyExW", "MinHook inline", "Track created/opened registry keys"},
    {"04_registry_hook", "advapi32.dll", "RegCreateKeyExA", "MinHook inline",
     "Track created/opened registry keys (ANSI)"},
    {"04_registry_hook", "advapi32.dll", "RegCloseKey", "MinHook inline", "Untrack closed registry keys"},
    {"04_registry_hook", "advapi32.dll", "RegQueryValueExW", "MinHook inline",
     "Spoof hardware identity registry values"},
    {"04_registry_hook", "advapi32.dll", "RegQueryValueExA", "MinHook inline",
     "Spoof hardware identity registry values (ANSI)"},
    {"04_registry_hook", "advapi32.dll", "RegGetValueW", "MinHook inline", "Spoof hardware identity registry values"},
    {"04_registry_hook", "ntdll.dll", "NtQueryKey", "Dynamic resolve",
     R"(Resolve HKEY handle to \REGISTRY\MACHINE or \REGISTRY\USER path)"},

    {"05_smbios_hook", "kernel32.dll", "GetSystemFirmwareTable", "MinHook inline", "Rewrite RSMB SMBIOS table strings"},

    {"06_wmi_hook", "ole32.dll", "CoInitialize", "MinHook inline", "Bootstrap COM WMI hooking"},
    {"06_wmi_hook", "ole32.dll", "CoInitializeEx", "MinHook inline", "Bootstrap COM WMI hooking"},
    {"06_wmi_hook", "ole32.dll", "CoCreateInstance", "MinHook inline", "Catch IWbemLocator instantiation"},
    {"06_wmi_hook", "COM/WMI", "IWbemLocator::ConnectServer", "Dynamic MinHook vtable",
     "Intercept WMI namespace connection"},
    {"06_wmi_hook", "COM/WMI", "IWbemServices::OpenNamespace", "Dynamic MinHook vtable",
     "Propagate WMI hooks to sub-namespaces"},
    {"06_wmi_hook", "COM/WMI", "IWbemServices::GetObject", "Dynamic MinHook vtable", "Hook returned IWbemClassObject"},
    {"06_wmi_hook", "COM/WMI", "IWbemServices::CreateClassEnum", "Dynamic MinHook vtable", "Hook returned enumerator"},
    {"06_wmi_hook", "COM/WMI", "IWbemServices::CreateInstanceEnum", "Dynamic MinHook vtable",
     "Hook returned enumerator"},
    {"06_wmi_hook", "COM/WMI", "IWbemServices::ExecQuery", "Dynamic MinHook vtable", "Hook returned enumerator"},
    {"06_wmi_hook", "COM/WMI", "IWbemServices::ExecNotificationQuery", "Dynamic MinHook vtable",
     "Hook returned enumerator"},
    {"06_wmi_hook", "COM/WMI", "IEnumWbemClassObject::Next", "Dynamic MinHook vtable", "Track enumerated WMI objects"},
    {"06_wmi_hook", "COM/WMI", "IEnumWbemClassObject::Release", "Dynamic MinHook vtable",
     "Release tracked WMI enumerator state"},
    {"06_wmi_hook", "COM/WMI", "IWbemClassObject::Get", "Dynamic MinHook vtable",
     "Rewrite hardware property VARIANT values"},

    {"07_process_bypass", "ntdll.dll", "NtQuerySystemInformation", "MinHook inline",
     "Spoof target process ImageName to WPFLauncher.exe"},
    {"07_process_bypass", "kernel32.dll", "OpenProcess", "MinHook inline",
     "Mark handles opened to mass_winui_process_id"},
    {"07_process_bypass", "kernel32.dll", "QueryFullProcessImageNameW", "MinHook inline",
     R"(Return spoofed \FeverApps\MC\WPFLauncher.exe path)"},
    {"07_process_bypass", "kernel32.dll", "CreateFileW", "MinHook inline", "Redirect launcher file path queries"},
    {"07_process_bypass", "kernel32.dll", "GetModuleFileNameA", "MinHook inline", "Spoof executable path (ANSI)"},
    {"07_process_bypass", "kernel32.dll", "GetModuleFileNameW", "MinHook inline", "Spoof executable path (Unicode)"},
    {"07_process_bypass", "kernel32.dll", "CloseHandle", "MinHook inline", "Clear marked OpenProcess handle table"},

    {"08_network_bypass", "iphlpapi.dll", "GetTcpTableInternal/IPv4", "MinHook internal",
     "Filter active local listener rows"},
    {"08_network_bypass", "iphlpapi.dll", "GetTcpTableInternal/IPv6Pid", "MinHook internal",
     "Filter active local IPv6 listener rows (PID)"},
    {"08_network_bypass", "iphlpapi.dll", "GetTcpTableInternal/IPv6Module", "MinHook internal",
     "Filter active local IPv6 listener rows (module)"},

    {"09_module_bypass", "kernel32.dll", "K32EnumProcessModules", "MinHook inline",
     "Return only modules matching 144-entry allowlist"},

    {"10_account_hook", "kernelbase.dll", "FindFirstFileExW", "MinHook inline",
     "Filter .minecraft account directories via user_list_info"},
    {"10_account_hook", "kernelbase.dll", "FindNextFileW", "MinHook inline",
     "Continue filtered .minecraft directory enumeration"},
    {"10_account_hook", "kernelbase.dll", "FindClose", "MinHook inline", "Close tracked directory search handle"},
    {"10_account_hook", "kernelbase.dll", "GetFileAttributesW", "MinHook inline",
     "Hide/virtualize account directory existence"},
    {"10_account_hook", "kernelbase.dll", "GetFileAttributesExW", "MinHook inline",
     "Hide/virtualize account directory metadata"},

    {"22_bootstrap_loadlib_hook", "kernel32.dll", "LoadLibraryA", "MinHook inline",
     "Trigger legacy packet redirect when MaxHook.dll loads"},
};

constexpr std::string_view kSmbiosFields[] = {
    "bios.vendor",
    "bios.version",
    "bios.release_date",
    "system.manufacturer",
    "system.product",
    "system.version",
    "system.serial_number",
    "system.sku",
    "baseboard.manufacturer",
    "baseboard.product",
    "baseboard.version",
    "baseboard.serial_number",
    "chassis.serial_number",
    "processor.socket",
    "processor.manufacturer",
    "processor.name",
    "processor.serial_number",
    "ram.device_locator",
    "ram.bank_locator",
    "ram.manufacturer",
    "ram.serial_number",
    "ram.part_number",
};

constexpr SpoofFieldSpec kWmiFields[] = {
    {"Win32_Processor", "ProcessorId"},
    {"Win32_Processor", "Name"},
    {"Win32_Processor", "Description"},
    {"Win32_Processor", "Caption"},
    {"Win32_Processor", "Manufacturer"},
    {"Win32_Processor", "SocketDesignation"},
    {"Win32_BIOS", "Manufacturer"},
    {"Win32_BIOS", "SMBIOSBIOSVersion"},
    {"Win32_BIOS", "Version"},
    {"Win32_BIOS", "ReleaseDate"},
    {"Win32_BaseBoard", "Manufacturer"},
    {"Win32_BaseBoard", "Product"},
    {"Win32_BaseBoard", "Model"},
    {"Win32_BaseBoard", "SerialNumber"},
    {"Win32_BaseBoard", "Version"},
    {"Win32_ComputerSystemProduct", "UUID"},
    {"Win32_ComputerSystemProduct", "Vendor"},
    {"Win32_ComputerSystemProduct", "Name"},
    {"Win32_ComputerSystemProduct", "Version"},
    {"Win32_ComputerSystem", "Manufacturer"},
    {"Win32_ComputerSystem", "Model"},
    {"Win32_ComputerSystem", "SystemSKUNumber"},
    {"Win32_VideoController", "Name"},
    {"Win32_VideoController", "AdapterCompatibility"},
    {"Win32_VideoController", "PNPDeviceID"},
    {"Win32_VideoController", "DriverVersion"},
    {"Win32_VideoController", "AdapterRAM"},
    {"Win32_PhysicalMemory", "BankLabel"},
    {"Win32_PhysicalMemory", "BankLocator"},
    {"Win32_PhysicalMemory", "DeviceLocator"},
    {"Win32_PhysicalMemory", "Manufacturer"},
    {"Win32_PhysicalMemory", "PartNumber"},
    {"Win32_PhysicalMemory", "SerialNumber"},
    {"Win32_DiskDrive", "SerialNumber"},
    {"Win32_DiskDrive", "DeviceID"},
    {"Win32_DiskDrive", "Name"},
    {"Win32_DiskDrive", "Model"},
    {"Win32_DiskDrive", "Size"},
};

constexpr std::string_view kRegistryValueNames[] = {
    "MachineGuid",           "ProductId",          "ProcessorName",    "ProcessorNameString",
    "VendorIdentifier",      "Identifier",         "BaseBoardProduct", "SystemProductName",
    "BaseBoardManufacturer", "SystemManufacturer", "DriverDesc",       "DeviceDesc",
};

}

std::span<const HookSpec> GetVerifiedHookCatalog() noexcept {
    return kHookCatalog;
}

std::span<const std::string_view> GetSmbiosSpoofFields() noexcept {
    return kSmbiosFields;
}

std::span<const SpoofFieldSpec> GetWmiSpoofFields() noexcept {
    return kWmiFields;
}

std::span<const std::string_view> GetRegistrySpoofValueNames() noexcept {
    return kRegistryValueNames;
}

}
