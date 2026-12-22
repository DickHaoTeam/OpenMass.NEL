#include "matrix_native/spoof_hooks.hpp"

#include "matrix_native/jni_abi.hpp"
#include "matrix_native/jvm_bridge.hpp"
#include "matrix_native/platform_util.hpp"

#include <winsock2.h>
#include <ws2tcpip.h>
#include <windows.h>
#include <iphlpapi.h>

#include <algorithm>
#include <cstring>
#include <format>
#include <mutex>
#include <string>
#include <utility>
#include <vector>

namespace matrix_native {

using namespace jni;

namespace {

RuntimeState* g_state = nullptr;
using GetAdaptersAddressesFn = ULONG(WINAPI*)(ULONG, ULONG, PVOID, PIP_ADAPTER_ADDRESSES, PULONG);
GetAdaptersAddressesFn g_orig_get_adapters = nullptr;

template <typename T> size_t AlignUp(size_t value) noexcept {
    const size_t a = alignof(T);
    return (value + a - 1) & ~(a - 1);
}

struct AdapterBlobBuilder {
    std::vector<std::uint8_t> data;
    std::vector<std::pair<size_t, size_t>> relocs;

    template <typename T> size_t AddStruct() {
        const size_t off = AlignUp<T>(data.size());
        data.resize(off + sizeof(T), 0);
        return off;
    }
    template <typename T> T* At(size_t off) {
        return reinterpret_cast<T*>(data.data() + off);
    }
    size_t AddWideString(std::wstring_view s) {
        const size_t off = (data.size() + 1) & ~static_cast<size_t>(1);
        data.resize(off + (s.size() + 1) * sizeof(wchar_t), 0);
        if (!s.empty()) {
            std::memcpy(data.data() + off, s.data(), s.size() * sizeof(wchar_t));
        }
        return off;
    }
    size_t AddAnsiString(std::string_view s) {
        const size_t off = data.size();
        data.resize(off + s.size() + 1, 0);
        if (!s.empty()) {
            std::memcpy(data.data() + off, s.data(), s.size());
        }
        return off;
    }
    size_t AddBytesAligned(const void* bytes, size_t size, size_t align) {
        const size_t off = (data.size() + align - 1) & ~(align - 1);
        data.resize(off + size, 0);
        if (bytes != nullptr && size != 0) {
            std::memcpy(data.data() + off, bytes, size);
        }
        return off;
    }
    void Reloc(size_t field_offset, size_t target_offset) {
        relocs.push_back({field_offset, target_offset});
    }
    void Apply(std::uint8_t* base) const {
        for (const auto& [field, target] : relocs) {
            void* ptr = base + target;
            std::memcpy(base + field, &ptr, sizeof(ptr));
        }
    }
};

size_t BuildUnicastChain(AdapterBlobBuilder& b, const AdapterProfileEntry& entry, ULONG family) {
    std::vector<size_t> nodes;
    auto add_node = [&](const std::uint8_t* addr_bytes, size_t addr_len, uint8_t prefix_len) {
        const size_t u = b.AddStruct<IP_ADAPTER_UNICAST_ADDRESS_LH>();
        auto* uni = b.At<IP_ADAPTER_UNICAST_ADDRESS_LH>(u);
        uni->Length = sizeof(IP_ADAPTER_UNICAST_ADDRESS_LH);
        uni->OnLinkPrefixLength = prefix_len;
        uni->DadState = IpDadStatePreferred;
        uni->ValidLifetime = 0xFFFFFFFFu;
        uni->PreferredLifetime = 0xFFFFFFFFu;
        uni->LeaseLifetime = 0xFFFFFFFFu;

        size_t sa_off = 0;
        uint32_t sa_len = 0;
        if (addr_len == 4) {
            SOCKADDR_IN sin{};
            sin.sin_family = AF_INET;
            sin.sin_port = 0;
            std::memcpy(&sin.sin_addr, addr_bytes, 4);
            sa_off = b.AddBytesAligned(&sin, sizeof(sin), alignof(SOCKADDR_IN));
            sa_len = sizeof(SOCKADDR_IN);
        } else {
            SOCKADDR_IN6 sin6{};
            sin6.sin6_family = AF_INET6;
            sin6.sin6_port = 0;
            std::memcpy(&sin6.sin6_addr, addr_bytes, 16);
            sa_off = b.AddBytesAligned(&sin6, sizeof(sin6), alignof(SOCKADDR_IN6));
            sa_len = sizeof(SOCKADDR_IN6);
        }
        uni = b.At<IP_ADAPTER_UNICAST_ADDRESS_LH>(u);
        uni->Address.iSockaddrLength = static_cast<INT>(sa_len);
        b.Reloc(u + offsetof(IP_ADAPTER_UNICAST_ADDRESS_LH, Address) + offsetof(SOCKET_ADDRESS, lpSockaddr), sa_off);
        nodes.push_back(u);
        (void)family;
    };

    if (family != AF_INET6) {
        uint8_t v4[4]{};
        if (ParseIpv4Octets(entry.ipv4_address, v4) == 4) {
            add_node(v4, 4, 24);
        }
    }
    if (family != AF_INET) {
        uint8_t v6[16]{};
        if (ParseIpv6Bytes(entry.ipv6_address, v6)) {
            add_node(v6, 16, 64);
        }
    }
    for (size_t i = 0; i + 1 < nodes.size(); ++i) {
        b.Reloc(nodes[i] + offsetof(IP_ADAPTER_UNICAST_ADDRESS_LH, Next), nodes[i + 1]);
    }
    return nodes.empty() ? 0 : nodes.front();
}

void BuildSyntheticAdapters(const HwidProfile& profile, ULONG family, AdapterBlobBuilder& b) {
    std::vector<size_t> adapter_nodes;
    std::size_t index = 1;
    for (const AdapterProfileEntry& entry : profile.adapters) {
        const size_t a = b.AddStruct<IP_ADAPTER_ADDRESSES_LH>();
        adapter_nodes.push_back(a);

        std::wstring friendly = Utf8ToWide(!entry.interface_name.empty() ? entry.interface_name : entry.name);
        std::wstring description =
            Utf8ToWide(!entry.interface_description.empty() ? entry.interface_description : entry.description);
        std::string adapter_name = !entry.name.empty() ? entry.name : entry.interface_name;
        if (adapter_name.empty()) {
            adapter_name = std::format("adapter{}", index);
        }
        if (friendly.empty())
            friendly = Utf8ToWide(adapter_name);
        if (description.empty())
            description = friendly;

        const size_t friendly_off = b.AddWideString(friendly);
        const size_t desc_off = b.AddWideString(description);
        const size_t ansi_off = b.AddAnsiString(adapter_name);
        const size_t unicast_head = BuildUnicastChain(b, entry, family);

        auto* node = b.At<IP_ADAPTER_ADDRESSES_LH>(a);
        node->Length = sizeof(IP_ADAPTER_ADDRESSES_LH);
        node->IfIndex = static_cast<IF_INDEX>(index);
        node->Ipv6IfIndex = static_cast<IF_INDEX>(index);
        node->IfType = IF_TYPE_ETHERNET_CSMACD;
        node->OperStatus = IfOperStatusUp;
        node->Mtu = 1500;
        node->DnsSuffix = nullptr;
        node->Ipv4Enabled = 1;
        node->Ipv6Enabled = 1;

        uint8_t mac[6]{};
        if (ParseMacAddress(entry.mac_address, mac)) {
            std::memcpy(node->PhysicalAddress, mac, 6);
            node->PhysicalAddressLength = 6;
        }

        b.Reloc(a + offsetof(IP_ADAPTER_ADDRESSES_LH, FriendlyName), friendly_off);
        b.Reloc(a + offsetof(IP_ADAPTER_ADDRESSES_LH, Description), desc_off);
        b.Reloc(a + offsetof(IP_ADAPTER_ADDRESSES_LH, AdapterName), ansi_off);
        if (unicast_head != 0) {
            b.Reloc(a + offsetof(IP_ADAPTER_ADDRESSES_LH, FirstUnicastAddress), unicast_head);
        }
        ++index;
    }
    for (size_t i = 0; i + 1 < adapter_nodes.size(); ++i) {
        b.Reloc(adapter_nodes[i] + offsetof(IP_ADAPTER_ADDRESSES_LH, Next), adapter_nodes[i + 1]);
    }
}

ULONG WINAPI GetAdaptersAddressesDetour(ULONG family, ULONG flags, PVOID reserved,
                                        PIP_ADAPTER_ADDRESSES adapter_addresses, PULONG size_pointer) {
    if (g_state == nullptr || g_state->profile.adapters.empty() || size_pointer == nullptr) {
        return g_orig_get_adapters ? g_orig_get_adapters(family, flags, reserved, adapter_addresses, size_pointer)
                                   : ERROR_INVALID_PARAMETER;
    }

    AdapterBlobBuilder blob;
    BuildSyntheticAdapters(g_state->profile, family, blob);
    const auto required = static_cast<ULONG>(blob.data.size());

    if (adapter_addresses == nullptr) {
        *size_pointer = required;
        return ERROR_BUFFER_OVERFLOW;
    }
    if (*size_pointer < required) {
        *size_pointer = required;
        return ERROR_BUFFER_OVERFLOW;
    }

    std::memcpy(adapter_addresses, blob.data.data(), blob.data.size());
    blob.Apply(reinterpret_cast<std::uint8_t*>(adapter_addresses));
    *size_pointer = required;
    g_state->logger.WriteLine("INFO", std::format("Adapter output validation passed count={} bytes={}",
                                                  g_state->profile.adapters.size(), blob.data.size()));
    return NO_ERROR;
}

struct NetMeta {
    bool ready = false;
    jclass ni_class = nullptr;
    jclass ia_class = nullptr;
    jclass iface_address_class = nullptr;
    jmethodID ia_get_by_address_bytes = nullptr;
    jmethodID ia_get_address = nullptr;
    jfieldID ni_name = nullptr;
    jfieldID ni_display_name = nullptr;
    jfieldID ni_index = nullptr;
    jfieldID ni_addrs = nullptr;
    jfieldID ni_bindings = nullptr;
    jfieldID ni_childs = nullptr;
    jfieldID iface_address_addr = nullptr;
    jfieldID iface_address_broadcast = nullptr;
    jfieldID iface_address_mask = nullptr;
};

NetMeta g_net_meta;
using GetAllFn = jobject(JNICALL*)(jni::JNIEnv*, jclass);
using GetByName0Fn = jobject(JNICALL*)(jni::JNIEnv*, jclass, jstring);
using GetByIndex0Fn = jobject(JNICALL*)(jni::JNIEnv*, jclass, jint);
using GetByInetAddress0Fn = jobject(JNICALL*)(jni::JNIEnv*, jclass, jobject);
using GetMacAddr0Fn = jbyteArray(JNICALL*)(jni::JNIEnv*, jclass, jbyteArray, jstring, jint);
using BoundInetAddress0Fn = jboolean(JNICALL*)(jni::JNIEnv*, jclass, jobject);

GetAllFn g_orig_get_all = nullptr;
GetByName0Fn g_orig_get_by_name0 = nullptr;
GetByIndex0Fn g_orig_get_by_index0 = nullptr;
GetByInetAddress0Fn g_orig_get_by_inet_address0 = nullptr;
GetMacAddr0Fn g_orig_get_mac_addr0 = nullptr;
BoundInetAddress0Fn g_orig_bound_inet_address0 = nullptr;

jobject BuildInetAddress(JNIEnv* env, const std::uint8_t* bytes, jsize len) {
    if (!g_net_meta.ready || env == nullptr)
        return nullptr;
    jbyteArray arr = jni::NewByteArray(env, len);
    if (arr == nullptr)
        return nullptr;
    jni::SetByteArrayRegion(env, arr, 0, len, reinterpret_cast<const jni::jbyte*>(bytes));
    const jvalue args[1] = {{.l = arr}};
    jobject obj = jni::CallStaticObjectMethodA(env, g_net_meta.ia_class, g_net_meta.ia_get_by_address_bytes, args);
    jni::DeleteLocalRef(env, arr);
    if (jni::ExceptionCheck(env)) {
        jni::ExceptionClear(env);
        return nullptr;
    }
    return obj;
}

jobject BuildInterfaceAddress(JNIEnv* env, const AdapterProfileEntry& entry, bool ipv6) {
    if (!g_net_meta.ready)
        return nullptr;
    std::uint8_t bytes[16]{};
    jsize len = 0;
    jshort mask = 0;
    if (!ipv6) {
        if (ParseIpv4Octets(entry.ipv4_address, bytes) != 4)
            return nullptr;
        len = 4;
        mask = 24;
    } else {
        if (!ParseIpv6Bytes(entry.ipv6_address, bytes))
            return nullptr;
        len = 16;
        mask = 64;
    }
    jobject inet = BuildInetAddress(env, bytes, len);
    if (inet == nullptr)
        return nullptr;
    jobject iface = jni::AllocObject(env, g_net_meta.iface_address_class);
    if (iface == nullptr) {
        jni::DeleteLocalRef(env, inet);
        return nullptr;
    }
    jni::SetObjectField(env, iface, g_net_meta.iface_address_addr, inet);
    if (!ipv6) {
        std::uint8_t broadcast[4] = {bytes[0], bytes[1], bytes[2], 255};
        jobject bcast = BuildInetAddress(env, broadcast, 4);
        if (bcast != nullptr) {
            jni::SetObjectField(env, iface, g_net_meta.iface_address_broadcast, bcast);
            jni::DeleteLocalRef(env, bcast);
        }
    }
    jni::SetShortField(env, iface, g_net_meta.iface_address_mask, mask);
    jni::DeleteLocalRef(env, inet);
    return iface;
}

jobject BuildNetworkInterface(JNIEnv* env, std::size_t index) {
    if (!g_net_meta.ready || env == nullptr || g_state == nullptr)
        return nullptr;
    const auto& adapters = g_state->profile.adapters;
    if (index >= adapters.size())
        return nullptr;
    const AdapterProfileEntry& entry = adapters[index];
    if (jni::PushLocalFrame(env, 32) != jni::kOk)
        return nullptr;

    jobject ni = jni::AllocObject(env, g_net_meta.ni_class);
    if (ni == nullptr) {
        jni::PopLocalFrame(env, nullptr);
        return nullptr;
    }

    const std::string name =
        !entry.interface_name.empty() ? entry.interface_name : (!entry.name.empty() ? entry.name : entry.description);
    const std::string display = !entry.interface_description.empty()
                                    ? entry.interface_description
                                    : (!entry.description.empty() ? entry.description : name);
    jstring jname = jni::NewStringUTF(env, name.c_str());
    jstring jdisplay = jni::NewStringUTF(env, display.c_str());
    if (jname != nullptr)
        jni::SetObjectField(env, ni, g_net_meta.ni_name, jname);
    if (jdisplay != nullptr)
        jni::SetObjectField(env, ni, g_net_meta.ni_display_name, jdisplay);
    jni::SetIntField(env, ni, g_net_meta.ni_index, static_cast<jni::jint>(index + 1));

    jobject addr0 = nullptr;
    jobject addr1 = nullptr;
    jobject bind0 = nullptr;
    jobject bind1 = nullptr;
    int addr_count = 0;
    if (!entry.ipv4_address.empty()) {
        uint8_t v4[4]{};
        if (ParseIpv4Octets(entry.ipv4_address, v4) == 4) {
            addr0 = BuildInetAddress(env, v4, 4);
            bind0 = BuildInterfaceAddress(env, entry, false);
            if (addr0 != nullptr)
                ++addr_count;
        }
    }
    if (!entry.ipv6_address.empty()) {
        uint8_t v6[16]{};
        if (ParseIpv6Bytes(entry.ipv6_address, v6)) {
            addr1 = BuildInetAddress(env, v6, 16);
            bind1 = BuildInterfaceAddress(env, entry, true);
            if (addr1 != nullptr)
                ++addr_count;
        }
    }
    jobjectArray addrs = jni::NewObjectArray(env, addr_count, g_net_meta.ia_class, nullptr);
    if (addrs != nullptr) {
        jsize pos = 0;
        if (addr0 != nullptr)
            jni::SetObjectArrayElement(env, addrs, pos++, addr0);
        if (addr1 != nullptr)
            jni::SetObjectArrayElement(env, addrs, pos++, addr1);
        jni::SetObjectField(env, ni, g_net_meta.ni_addrs, addrs);
    }
    jobjectArray bindings = jni::NewObjectArray(env, addr_count, g_net_meta.iface_address_class, nullptr);
    if (bindings != nullptr) {
        jsize pos = 0;
        if (bind0 != nullptr)
            jni::SetObjectArrayElement(env, bindings, pos++, bind0);
        if (bind1 != nullptr)
            jni::SetObjectArrayElement(env, bindings, pos++, bind1);
        jni::SetObjectField(env, ni, g_net_meta.ni_bindings, bindings);
    }
    jobjectArray childs = jni::NewObjectArray(env, 0, g_net_meta.ni_class, nullptr);
    if (childs != nullptr) {
        jni::SetObjectField(env, ni, g_net_meta.ni_childs, childs);
    }
    return jni::PopLocalFrame(env, ni);
}

bool AdapterNameMatches(const AdapterProfileEntry& e, std::string_view name) {
    return EqualsIgnoreCaseAscii(e.interface_name, name) || EqualsIgnoreCaseAscii(e.name, name) ||
           EqualsIgnoreCaseAscii(e.description, name);
}

int FindAdapterByName(std::string_view name) {
    if (g_state == nullptr)
        return -1;
    const auto& adapters = g_state->profile.adapters;
    for (std::size_t i = 0; i < adapters.size(); ++i) {
        if (AdapterNameMatches(adapters[i], name)) {
            return static_cast<int>(i);
        }
    }
    return -1;
}

int FindAdapterByAddressBytes(jni::JNIEnv* env, const std::uint8_t* bytes, jsize len) {
    if (g_state == nullptr || bytes == nullptr)
        return -1;
    const auto& adapters = g_state->profile.adapters;
    for (std::size_t i = 0; i < adapters.size(); ++i) {
        if (len == 4) {
            uint8_t v4[4]{};
            if (ParseIpv4Octets(adapters[i].ipv4_address, v4) == 4 && std::memcmp(v4, bytes, 4) == 0) {
                return static_cast<int>(i);
            }
        } else if (len == 16) {
            uint8_t v6[16]{};
            if (ParseIpv6Bytes(adapters[i].ipv6_address, v6) && std::memcmp(v6, bytes, 16) == 0) {
                return static_cast<int>(i);
            }
        }
    }
    (void)env;
    return -1;
}

jint GetInetAddressBytes(JNIEnv* env, jobject inet, std::uint8_t out[16], jsize& out_len) {
    if (inet == nullptr || g_net_meta.ia_get_address == nullptr)
        return -1;
    const jvalue no_args[1] = {};
    jobject arr = jni::CallObjectMethodA(env, inet, g_net_meta.ia_get_address, no_args);
    if (arr == nullptr || jni::ExceptionCheck(env)) {
        jni::ExceptionClear(env);
        return -1;
    }
    out_len = jni::GetArrayLength(env, static_cast<jbyteArray>(arr));
    if (out_len != 4 && out_len != 16) {
        jni::DeleteLocalRef(env, arr);
        return -1;
    }
    jni::GetByteArrayRegion(env, static_cast<jbyteArray>(arr), 0, out_len, reinterpret_cast<jni::jbyte*>(out));
    jni::DeleteLocalRef(env, arr);
    return 0;
}

jobject JNICALL DetourGetAll(JNIEnv* env, jclass cls) {
    if (g_state == nullptr || g_state->profile.adapters.empty() || !g_net_meta.ready) {
        return g_orig_get_all ? g_orig_get_all(env, cls) : nullptr;
    }
    const auto count = static_cast<jsize>(g_state->profile.adapters.size());
    jobjectArray arr = jni::NewObjectArray(env, count, g_net_meta.ni_class, nullptr);
    if (arr == nullptr)
        return nullptr;
    for (jsize i = 0; i < count; ++i) {
        jobject ni = BuildNetworkInterface(env, static_cast<std::size_t>(i));
        if (ni != nullptr) {
            jni::SetObjectArrayElement(env, arr, i, ni);
            jni::DeleteLocalRef(env, ni);
        }
    }
    return arr;
}

jobject JNICALL DetourGetByName0(JNIEnv* env, jclass cls, jstring name) {
    if (g_state == nullptr || g_state->profile.adapters.empty() || name == nullptr) {
        return g_orig_get_by_name0 ? g_orig_get_by_name0(env, cls, name) : nullptr;
    }
    const char* chars = jni::GetStringUTFChars(env, name, nullptr);
    if (chars == nullptr)
        return nullptr;
    const int idx = FindAdapterByName(chars);
    jni::ReleaseStringUTFChars(env, name, chars);
    if (idx < 0)
        return nullptr;
    return BuildNetworkInterface(env, static_cast<std::size_t>(idx));
}

jobject JNICALL DetourGetByIndex0(JNIEnv* env, jclass cls, jint index) {
    if (g_state == nullptr || g_state->profile.adapters.empty()) {
        return g_orig_get_by_index0 ? g_orig_get_by_index0(env, cls, index) : nullptr;
    }
    if (index < 1 || static_cast<std::size_t>(index) > g_state->profile.adapters.size())
        return nullptr;
    return BuildNetworkInterface(env, static_cast<std::size_t>(index - 1));
}

jobject JNICALL DetourGetByInetAddress0(JNIEnv* env, jclass cls, jobject addr) {
    if (g_state == nullptr || g_state->profile.adapters.empty() || addr == nullptr) {
        return g_orig_get_by_inet_address0 ? g_orig_get_by_inet_address0(env, cls, addr) : nullptr;
    }
    std::uint8_t bytes[16]{};
    jsize len = 0;
    if (GetInetAddressBytes(env, addr, bytes, len) != 0)
        return nullptr;
    const int idx = FindAdapterByAddressBytes(env, bytes, len);
    if (idx < 0)
        return nullptr;
    return BuildNetworkInterface(env, static_cast<std::size_t>(idx));
}

jbyteArray JNICALL DetourGetMacAddr0(JNIEnv* env, jclass cls, jbyteArray in_addr, jstring name, jint ind) {
    if (g_state == nullptr || g_state->profile.adapters.empty()) {
        return g_orig_get_mac_addr0 ? g_orig_get_mac_addr0(env, cls, in_addr, name, ind) : nullptr;
    }
    int idx = -1;
    if (name != nullptr) {
        const char* chars = jni::GetStringUTFChars(env, name, nullptr);
        if (chars != nullptr) {
            idx = FindAdapterByName(chars);
            jni::ReleaseStringUTFChars(env, name, chars);
        }
    }
    if (idx < 0 && ind >= 1 && static_cast<std::size_t>(ind) <= g_state->profile.adapters.size()) {
        idx = ind - 1;
    }
    if (idx < 0 && in_addr != nullptr) {
        const jsize len = jni::GetArrayLength(env, in_addr);
        if (len == 4 || len == 16) {
            std::uint8_t bytes[16]{};
            jni::GetByteArrayRegion(env, in_addr, 0, len, reinterpret_cast<jni::jbyte*>(bytes));
            idx = FindAdapterByAddressBytes(env, bytes, len);
        }
    }
    if (idx < 0)
        return nullptr;
    uint8_t mac[6]{};
    if (!ParseMacAddress(g_state->profile.adapters[static_cast<std::size_t>(idx)].mac_address, mac)) {
        return nullptr;
    }
    jbyteArray out = jni::NewByteArray(env, 6);
    if (out != nullptr) {
        jni::SetByteArrayRegion(env, out, 0, 6, reinterpret_cast<const jni::jbyte*>(mac));
    }
    return out;
}

jboolean JNICALL DetourBoundInetAddress0(JNIEnv* env, jclass cls, jobject addr) {
    if (g_state == nullptr || g_state->profile.adapters.empty() || addr == nullptr) {
        return g_orig_bound_inet_address0 ? g_orig_bound_inet_address0(env, cls, addr) : jni::kFalse;
    }
    std::uint8_t bytes[16]{};
    jsize len = 0;
    if (GetInetAddressBytes(env, addr, bytes, len) != 0)
        return jni::kFalse;
    return FindAdapterByAddressBytes(env, bytes, len) >= 0 ? jni::kTrue : jni::kFalse;
}

bool InstallHookForExport(RuntimeState& state, HMODULE net, const char* name, void* detour, void** original) {
    FARPROC proc = ::GetProcAddress(net, name);
    if (proc == nullptr) {
        state.logger.WriteLine("ERROR",
                               std::format("Java adapter hook missing export={} error={}", name, ::GetLastError()));
        return false;
    }
    if (!state.hooks.CreateAndEnableHook(reinterpret_cast<void*>(proc), detour, original)) {
        state.logger.WriteLine(
            "ERROR", std::format("Java adapter hook failed export={} target={}", name, reinterpret_cast<void*>(proc)));
        return false;
    }
    return true;
}

}

bool InstallAdapterHooks(RuntimeState& state) {
    g_state = &state;
    HMODULE iphlp = ::LoadLibraryW(L"iphlpapi.dll");
    if (iphlp == nullptr) {
        state.logger.WriteLine("ERROR",
                               std::format("adapter hook failed stage=load-iphlpapi error={}", ::GetLastError()));
        return false;
    }
    (void)state.hooks.PinModule(iphlp);
    if (!state.hooks.CreateAndEnableHookApi(L"iphlpapi.dll", "GetAdaptersAddresses",
                                            reinterpret_cast<void*>(&GetAdaptersAddressesDetour),
                                            reinterpret_cast<void**>(&g_orig_get_adapters))) {
        state.logger.WriteLine("ERROR", "adapter hook failed stage=install GetAdaptersAddresses");
        return false;
    }
    state.logger.WriteLine("INFO", "adapter hook ready");
    return true;
}

bool InstallJavaNetworkHooks(RuntimeState& state, jni::JNIEnv* env) {
    if (env == nullptr || g_net_meta.ready) {
        return g_net_meta.ready;
    }
    HMODULE net = ::GetModuleHandleW(L"net.dll");
    if (net == nullptr) {
        state.logger.WriteLine("WARN", "Java adapter hook skipped stage=pin-net-module error=2");
        return false;
    }
    (void)state.hooks.PinModule(net);

    jclass ni = jni::FindClass(env, "java/net/NetworkInterface");
    jclass ia = jni::FindClass(env, "java/net/InetAddress");
    jclass iface = jni::FindClass(env, "java/net/InterfaceAddress");
    if (ni == nullptr || ia == nullptr || iface == nullptr || jni::ExceptionCheck(env)) {
        jni::ExceptionClear(env);
        if (ni != nullptr)
            jni::DeleteLocalRef(env, ni);
        if (ia != nullptr)
            jni::DeleteLocalRef(env, ia);
        if (iface != nullptr)
            jni::DeleteLocalRef(env, iface);
        state.logger.WriteLine("ERROR", "Java adapter hook failed stage=metadata");
        return false;
    }

    jmethodID get_by_bytes = jni::GetStaticMethodID(env, ia, "getByAddress", "([B)Ljava/net/InetAddress;");
    if (get_by_bytes == nullptr) {
        jni::ExceptionClear(env);
        get_by_bytes = jni::GetStaticMethodID(env, ia, "getByAddress", "(Ljava/lang/String;[B)Ljava/net/InetAddress;");
    }
    jmethodID get_address = jni::GetMethodID(env, ia, "getAddress", "()[B");
    if (get_by_bytes == nullptr || get_address == nullptr || jni::ExceptionCheck(env)) {
        jni::ExceptionClear(env);
        jni::DeleteLocalRef(env, ni);
        jni::DeleteLocalRef(env, ia);
        jni::DeleteLocalRef(env, iface);
        state.logger.WriteLine("ERROR", "Java adapter hook failed stage=metadata");
        return false;
    }

    NetMeta meta;
    meta.ni_class = static_cast<jclass>(jni::NewGlobalRef(env, ni));
    meta.ia_class = static_cast<jclass>(jni::NewGlobalRef(env, ia));
    meta.iface_address_class = static_cast<jclass>(jni::NewGlobalRef(env, iface));
    meta.ia_get_by_address_bytes = get_by_bytes;
    meta.ia_get_address = get_address;
    meta.ni_name = jni::GetFieldID(env, ni, "name", "Ljava/lang/String;");
    meta.ni_display_name = jni::GetFieldID(env, ni, "displayName", "Ljava/lang/String;");
    meta.ni_index = jni::GetFieldID(env, ni, "index", "I");
    meta.ni_addrs = jni::GetFieldID(env, ni, "addrs", "[Ljava/net/InetAddress;");
    meta.ni_bindings = jni::GetFieldID(env, ni, "bindings", "[Ljava/net/InterfaceAddress;");
    meta.ni_childs = jni::GetFieldID(env, ni, "childs", "[Ljava/net/NetworkInterface;");
    meta.iface_address_addr = jni::GetFieldID(env, iface, "address", "Ljava/net/InetAddress;");
    meta.iface_address_broadcast = jni::GetFieldID(env, iface, "broadcast", "Ljava/net/InetAddress;");
    meta.iface_address_mask = jni::GetFieldID(env, iface, "maskLength", "S");
    jni::DeleteLocalRef(env, ni);
    jni::DeleteLocalRef(env, ia);
    jni::DeleteLocalRef(env, iface);
    if (jni::ExceptionCheck(env) || meta.ni_name == nullptr || meta.ni_display_name == nullptr ||
        meta.ni_index == nullptr || meta.ni_addrs == nullptr || meta.ni_bindings == nullptr ||
        meta.ni_childs == nullptr || meta.iface_address_addr == nullptr || meta.iface_address_broadcast == nullptr ||
        meta.iface_address_mask == nullptr) {
        jni::ExceptionClear(env);
        state.logger.WriteLine("ERROR", "Java adapter hook failed stage=metadata");
        return false;
    }
    g_net_meta = meta;
    g_net_meta.ready = true;

    bool ok = true;
    ok &= InstallHookForExport(state, net, "Java_java_net_NetworkInterface_getAll",
                               reinterpret_cast<void*>(&DetourGetAll), reinterpret_cast<void**>(&g_orig_get_all));
    ok &= InstallHookForExport(state, net, "Java_java_net_NetworkInterface_getByName0",
                               reinterpret_cast<void*>(&DetourGetByName0),
                               reinterpret_cast<void**>(&g_orig_get_by_name0));
    ok &= InstallHookForExport(state, net, "Java_java_net_NetworkInterface_getByIndex0",
                               reinterpret_cast<void*>(&DetourGetByIndex0),
                               reinterpret_cast<void**>(&g_orig_get_by_index0));
    ok &= InstallHookForExport(state, net, "Java_java_net_NetworkInterface_getByInetAddress0",
                               reinterpret_cast<void*>(&DetourGetByInetAddress0),
                               reinterpret_cast<void**>(&g_orig_get_by_inet_address0));
    ok &= InstallHookForExport(state, net, "Java_java_net_NetworkInterface_getMacAddr0",
                               reinterpret_cast<void*>(&DetourGetMacAddr0),
                               reinterpret_cast<void**>(&g_orig_get_mac_addr0));
    ok &= InstallHookForExport(state, net, "Java_java_net_NetworkInterface_boundInetAddress0",
                               reinterpret_cast<void*>(&DetourBoundInetAddress0),
                               reinterpret_cast<void**>(&g_orig_bound_inet_address0));
    if (ok) {
        state.logger.WriteLine("INFO", "Java NetworkInterface hooks ready");
    } else {
        state.logger.WriteLine("ERROR", "Java adapter hook failed stage=install");
    }
    return ok;
}

}
