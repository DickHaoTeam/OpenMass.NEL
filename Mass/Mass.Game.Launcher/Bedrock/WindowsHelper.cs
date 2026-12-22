using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace Mass.Game.Launcher.Bedrock;

public static class WindowsHelper
{
    public struct StartupInfo
    {
        public uint Size;

        public string Reserved;

        public string Desktop;

        public string Title;

        public uint X;

        public uint Y;

        public uint XSize;

        public uint YSize;

        public uint XCountChars;

        public uint YCountChars;

        public uint FillAttribute;

        public uint Flags;

        public short ShowWindow;

        public short Reserved2;

        public nint Reserved2Ptr;

        public nint StdInputHandle;

        public nint StdOutputHandle;

        public nint StdErrorHandle;
    }

    public struct ProcessInformation
    {
        public nint ProcessHandle;

        public nint ThreadHandle;

        public int ProcessId;

        public int ThreadId;
    }

    public const uint CreateNoWindow = 134217728u;

    public const uint CreateSuspended = 4u;

    public const uint MemoryCommit = 4096u;

    public const uint MemoryReserve = 8192u;

    public const uint PageReadwrite = 4u;

    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
    public static extern nint OpenProcess(uint processAccess, bool bInheritHandle, int processId);

    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
    public static extern nint GetProcAddress(nint hModule, string lpProcName);

    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
    public static extern nint GetModuleHandle(string lpModuleName);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    public static extern nint VirtualAllocEx(nint hProcess, nint lpAddress, uint dwSize, uint flAllocationType, uint flProtect);

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool WriteProcessMemory(nint hProcess, nint lpBaseAddress, byte[] lpBuffer, uint nSize, out nint lpNumberOfBytesWritten);

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern nint CreateRemoteThread(nint hProcess, nint lpThreadAttributes, uint dwStackSize, nint lpStartAddress, nint lpParameter, uint dwCreationFlags, nint lpThreadId);

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern uint ResumeThread(nint hThread);

    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
    public static extern bool CreateProcess(string lpApplicationName, string? lpCommandLine, nint lpProcessAttributes, nint lpThreadAttributes, bool bInheritHandles, uint dwCreationFlags, nint lpEnvironment, string? lpCurrentDirectory, [In] ref StartupInfo lpStartupInfo, out ProcessInformation lpProcessInformation);

    public static ProcessInformation CreateSuspendedProcess(string path, string? commandLine = null)
    {
        StartupInfo lpStartupInfo = default;
        lpStartupInfo.Size = (uint)Marshal.SizeOf(lpStartupInfo);
        if (!CreateProcess(path, commandLine, IntPtr.Zero, IntPtr.Zero, bInheritHandles: false, 134217732u, IntPtr.Zero, null, ref lpStartupInfo, out var lpProcessInformation))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        return lpProcessInformation;
    }

    public static void InjectRemoteThread(nint processHandle, string dllPath)
    {
        var bytes = Encoding.ASCII.GetBytes(dllPath + "\0");
        var num = (uint)bytes.Length;
        var num2 = VirtualAllocEx(processHandle, IntPtr.Zero, num, 12288u, 4u);
        if (num2 == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        if (!WriteProcessMemory(processHandle, num2, bytes, num, out var _))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        var procAddress = GetProcAddress(GetModuleHandle("kernel32.dll"), "LoadLibraryA");
        if (procAddress == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        if (CreateRemoteThread(processHandle, IntPtr.Zero, 0u, procAddress, num2, 0u, IntPtr.Zero) == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }
}
