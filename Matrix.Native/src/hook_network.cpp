#include "matrix_native/spoof_hooks.hpp"

#include "matrix_native/platform_util.hpp"

#include <winsock2.h>
#include <ws2tcpip.h>
#include <windows.h>
#include <iphlpapi.h>

#include <cstddef>
#include <cstring>
#include <format>

namespace matrix_native {

namespace {

RuntimeState* g_state = nullptr;

using GetExtendedTcpTableFn = ULONG(WINAPI*)(PVOID, PDWORD, BOOL, ULONG, TCP_TABLE_CLASS, ULONG);
using GetTcpTable2Fn = ULONG(WINAPI*)(PMIB_TCPTABLE2, PULONG, BOOL);
using GetTcp6Table2Fn = ULONG(WINAPI*)(PMIB_TCP6TABLE2, PULONG, BOOL);

GetExtendedTcpTableFn g_orig_ext_tcp_table = nullptr;
GetTcpTable2Fn g_orig_tcp_table2 = nullptr;
GetTcp6Table2Fn g_orig_tcp6_table2 = nullptr;

struct RowLayout {
    const char* family;
    std::uint32_t table_off;
    std::uint32_t row_size;
    std::uint32_t state_off;
    std::uint32_t port_off;
    int pid_off;
};

constexpr RowLayout kTcpV4Basic{
    "IPv4",
    static_cast<std::uint32_t>(offsetof(MIB_TCPTABLE, table)),
    static_cast<std::uint32_t>(sizeof(MIB_TCPROW)),
    static_cast<std::uint32_t>(offsetof(MIB_TCPROW, dwState)),
    static_cast<std::uint32_t>(offsetof(MIB_TCPROW, dwLocalPort)),
    -1,
};
constexpr RowLayout kTcpV4OwnerPid{
    "IPv4",
    static_cast<std::uint32_t>(offsetof(MIB_TCPTABLE_OWNER_PID, table)),
    static_cast<std::uint32_t>(sizeof(MIB_TCPROW_OWNER_PID)),
    static_cast<std::uint32_t>(offsetof(MIB_TCPROW_OWNER_PID, dwState)),
    static_cast<std::uint32_t>(offsetof(MIB_TCPROW_OWNER_PID, dwLocalPort)),
    static_cast<int>(offsetof(MIB_TCPROW_OWNER_PID, dwOwningPid)),
};
constexpr RowLayout kTcpV4OwnerModule{
    "IPv4",
    static_cast<std::uint32_t>(offsetof(MIB_TCPTABLE_OWNER_MODULE, table)),
    static_cast<std::uint32_t>(sizeof(MIB_TCPROW_OWNER_MODULE)),
    static_cast<std::uint32_t>(offsetof(MIB_TCPROW_OWNER_MODULE, dwState)),
    static_cast<std::uint32_t>(offsetof(MIB_TCPROW_OWNER_MODULE, dwLocalPort)),
    static_cast<int>(offsetof(MIB_TCPROW_OWNER_MODULE, dwOwningPid)),
};
constexpr RowLayout kTcpV4Table2{
    "IPv4",
    static_cast<std::uint32_t>(offsetof(MIB_TCPTABLE2, table)),
    static_cast<std::uint32_t>(sizeof(MIB_TCPROW2)),
    static_cast<std::uint32_t>(offsetof(MIB_TCPROW2, dwState)),
    static_cast<std::uint32_t>(offsetof(MIB_TCPROW2, dwLocalPort)),
    static_cast<int>(offsetof(MIB_TCPROW2, dwOwningPid)),
};
constexpr RowLayout kTcpV6OwnerPid{
    "IPv6",
    static_cast<std::uint32_t>(offsetof(MIB_TCP6TABLE_OWNER_PID, table)),
    static_cast<std::uint32_t>(sizeof(MIB_TCP6ROW_OWNER_PID)),
    static_cast<std::uint32_t>(offsetof(MIB_TCP6ROW_OWNER_PID, dwState)),
    static_cast<std::uint32_t>(offsetof(MIB_TCP6ROW_OWNER_PID, dwLocalPort)),
    static_cast<int>(offsetof(MIB_TCP6ROW_OWNER_PID, dwOwningPid)),
};
constexpr RowLayout kTcpV6OwnerModule{
    "IPv6",
    static_cast<std::uint32_t>(offsetof(MIB_TCP6TABLE_OWNER_MODULE, table)),
    static_cast<std::uint32_t>(sizeof(MIB_TCP6ROW_OWNER_MODULE)),
    static_cast<std::uint32_t>(offsetof(MIB_TCP6ROW_OWNER_MODULE, dwState)),
    static_cast<std::uint32_t>(offsetof(MIB_TCP6ROW_OWNER_MODULE, dwLocalPort)),
    static_cast<int>(offsetof(MIB_TCP6ROW_OWNER_MODULE, dwOwningPid)),
};
constexpr RowLayout kTcpV6Table2{
    "IPv6",
    static_cast<std::uint32_t>(offsetof(MIB_TCP6TABLE2, table)),
    static_cast<std::uint32_t>(sizeof(MIB_TCP6ROW2)),
    static_cast<std::uint32_t>(offsetof(MIB_TCP6ROW2, State)),
    static_cast<std::uint32_t>(offsetof(MIB_TCP6ROW2, dwLocalPort)),
    static_cast<int>(offsetof(MIB_TCP6ROW2, dwOwningPid)),
};

std::uint16_t ActiveRelayPort() {
    return g_state != nullptr ? g_state->active_relay_port.load() : 0;
}

void FilterTableRows(const RowLayout& layout, PVOID table, PDWORD size_ptr) {
    if (table == nullptr || size_ptr == nullptr || *size_ptr < layout.table_off)
        return;
    auto* bytes = static_cast<std::uint8_t*>(table);
    std::uint32_t count = 0;
    std::memcpy(&count, bytes, sizeof(count));
    if (count == 0 || count > 65535)
        return;
    const std::size_t expected =
        static_cast<std::size_t>(layout.table_off) + static_cast<std::size_t>(count) * layout.row_size;
    if (*size_ptr < expected) {
        return;
    }
    const DWORD self_pid = ::GetCurrentProcessId();
    const std::uint16_t relay_port = ActiveRelayPort();
    std::uint32_t kept = 0;
    std::uint32_t removed = 0;
    for (std::uint32_t i = 0; i < count; ++i) {
        const std::uint8_t* row = bytes + layout.table_off + static_cast<std::size_t>(i) * layout.row_size;
        std::uint32_t state = 0;
        std::uint32_t port_raw = 0;
        std::memcpy(&state, row + layout.state_off, sizeof(state));
        std::memcpy(&port_raw, row + layout.port_off, sizeof(port_raw));
        const std::uint16_t port = ::ntohs(static_cast<u_short>(port_raw & 0xFFFFu));
        bool drop = false;
        if (state == MIB_TCP_STATE_LISTEN) {
            if (layout.pid_off >= 0) {
                std::uint32_t pid = 0;
                std::memcpy(&pid, row + layout.pid_off, sizeof(pid));
                if (pid == self_pid)
                    drop = true;
            }
            if (relay_port != 0 && port == relay_port)
                drop = true;
        }
        if (drop) {
            ++removed;
            continue;
        }
        if (kept != i) {
            std::memcpy(bytes + layout.table_off + static_cast<std::size_t>(kept) * layout.row_size, row,
                        layout.row_size);
        }
        ++kept;
    }
    if (removed == 0)
        return;
    std::memcpy(bytes, &kept, sizeof(kept));
    *size_ptr = static_cast<DWORD>(layout.table_off + static_cast<std::size_t>(kept) * layout.row_size);
    if (g_state != nullptr) {
        g_state->logger.WriteLine("INFO", std::format("Network TCP table filtered family={} rows={} listeners={}",
                                                      layout.family, count, removed));
    }
}

ULONG WINAPI GetExtendedTcpTableDetour(PVOID table, PDWORD size, BOOL order, ULONG af, TCP_TABLE_CLASS table_class,
                                       ULONG reserved) {
    const ULONG st = g_orig_ext_tcp_table(table, size, order, af, table_class, reserved);
    if (st != NO_ERROR || table == nullptr || size == nullptr) {
        return st;
    }
    const bool v6 = af == AF_INET6;
    switch (table_class) {
    case TCP_TABLE_BASIC_LISTENER:
    case TCP_TABLE_BASIC_ALL:
        if (!v6) {
            FilterTableRows(kTcpV4Basic, table, size);
        }
        break;
    case TCP_TABLE_OWNER_PID_LISTENER:
    case TCP_TABLE_OWNER_PID_ALL:
        FilterTableRows(v6 ? kTcpV6OwnerPid : kTcpV4OwnerPid, table, size);
        break;
    case TCP_TABLE_OWNER_MODULE_LISTENER:
    case TCP_TABLE_OWNER_MODULE_ALL:
        FilterTableRows(v6 ? kTcpV6OwnerModule : kTcpV4OwnerModule, table, size);
        break;
    default:
        break;
    }
    return st;
}

ULONG WINAPI GetTcpTable2Detour(PMIB_TCPTABLE2 table, PULONG size, BOOL order) {
    const ULONG st = g_orig_tcp_table2(table, size, order);
    if (st == NO_ERROR && table != nullptr && size != nullptr) {
        FilterTableRows(kTcpV4Table2, table, size);
    }
    return st;
}

ULONG WINAPI GetTcp6Table2Detour(PMIB_TCP6TABLE2 table, PULONG size, BOOL order) {
    const ULONG st = g_orig_tcp6_table2(table, size, order);
    if (st == NO_ERROR && table != nullptr && size != nullptr) {
        FilterTableRows(kTcpV6Table2, table, size);
    }
    return st;
}

}

bool InstallNetworkBypassHooks(RuntimeState& state) {
    g_state = &state;
    HMODULE iphlp = ::LoadLibraryW(L"iphlpapi.dll");
    if (iphlp == nullptr) {
        state.logger.WriteLine("ERROR",
                               std::format("Network hook failed stage=load-iphlpapi error={}", ::GetLastError()));
        return false;
    }
    (void)state.hooks.PinModule(iphlp);

    const void* export_ext = reinterpret_cast<const void*>(::GetProcAddress(iphlp, "GetExtendedTcpTable"));
    const void* export_v4 = reinterpret_cast<const void*>(::GetProcAddress(iphlp, "GetTcpTable2"));
    const void* export_v6 = reinterpret_cast<const void*>(::GetProcAddress(iphlp, "GetTcp6Table2"));
    if (export_ext == nullptr || export_v4 == nullptr || export_v6 == nullptr) {
        state.logger.WriteLine("ERROR", "Network hook failed stage=resolve-export");
        return false;
    }

    bool exports_ok = true;
    exports_ok &= state.hooks.CreateAndEnableHook(const_cast<void*>(export_ext),
                                                  reinterpret_cast<void*>(&GetExtendedTcpTableDetour),
                                                  reinterpret_cast<void**>(&g_orig_ext_tcp_table));
    exports_ok &=
        state.hooks.CreateAndEnableHook(const_cast<void*>(export_v4), reinterpret_cast<void*>(&GetTcpTable2Detour),
                                        reinterpret_cast<void**>(&g_orig_tcp_table2));
    exports_ok &=
        state.hooks.CreateAndEnableHook(const_cast<void*>(export_v6), reinterpret_cast<void*>(&GetTcp6Table2Detour),
                                        reinterpret_cast<void**>(&g_orig_tcp6_table2));

    state.logger.WriteLine("INFO", std::format("Network hooks ready exports={} (internal blind scan disabled)",
                                               exports_ok ? "yes" : "no"));
    return exports_ok;
}

}
