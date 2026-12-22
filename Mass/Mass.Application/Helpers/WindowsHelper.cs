using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Mass.Application.Helpers;

public static class WindowsHelper
{
    private struct UnicodeString(ushort length, ushort maximumLength, nint buffer)
    {
        public ushort Length = length;

        public ushort MaximumLength = maximumLength;

        public nint Buffer = buffer;
    }

    private struct ObjectNameInformationObject(WindowsHelper.UnicodeString name)
    {
        public UnicodeString Name = name;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool TerminateProcess(nint hProcess, uint uExitCode);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern nint FindWindowEx(nint parentHandle, nint childAfter, string className, string windowTitle);

    [DllImport("kernel32.dll")]
    public static extern bool IsDebuggerPresent();

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool CheckRemoteDebuggerPresent(nint hProcess, ref bool isDebuggerPresent);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern int GetClassName(nint hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DuplicateHandle(nint hSourceProcessHandle, nint hSourceHandle, nint hTargetProcessHandle, out nint lpTargetHandle, uint dwDesiredAccess, bool bInheritHandle, uint dwOptions);

    [DllImport("kernel32.dll")]
    private static extern nint GetCurrentProcess();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetProcessHandleCount(nint hProcess, out uint pdwHandleCount);

    [DllImport("kernel32.dll")]
    private static extern int CloseHandle(nint hObject);

    [DllImport("ntdll.dll")]
    private static extern int ZwQueryObject(nint handle, int objectInformationClass, nint objectInformation, int objectInformationLength, ref int returnLength);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool CreateSymbolicLink(string lpSymlinkFileName, string lpTargetFileName, uint dwFlags);

    public static bool KillProcess(int processId, uint code)
    {
        var num = OpenProcess(1u, bInheritHandle: false, processId);
        if (num == IntPtr.Zero)
        {
            return false;
        }
        try
        {
            return TerminateProcess(processId, code);
        }
        finally
        {
            CloseHandle(num);
        }
    }

    public static async Task<string?> GetThreadObjectNameAsync(int processId, string objectNamePart, int timeoutPerHandleMs = 200)
    {
        var processHandle = OpenProcess(1088u, bInheritHandle: false, processId);
        if (processHandle == IntPtr.Zero)
        {
            return null;
        }
        try
        {
            if (!GetProcessHandleCount(processHandle, out var _))
            {
                return null;
            }
            for (nint sHandle = 4; sHandle < 65536; sHandle += 4)
            {
                if (!DuplicateHandle(processHandle, sHandle, GetCurrentProcess(), out var tHandle, 0u, bInheritHandle: false, 2u))
                {
                    continue;
                }
                try
                {
                    var text = await Task.Run(() => QueryObjectNameWithTimeout(tHandle, (uint)timeoutPerHandleMs));
                    if (!string.IsNullOrEmpty(text) && text.Contains(objectNamePart, StringComparison.OrdinalIgnoreCase))
                    {
                        return text;
                    }
                }
                finally
                {
                    CloseHandle(tHandle);
                }
            }
        }
        finally
        {
            CloseHandle(processHandle);
        }
        return null;
    }

    private static string? QueryObjectNameWithTimeout(nint handle, uint timeoutMs)
    {
        string? result = null;
        var thread = new Thread(() =>
        {
            result = RawQueryObjectName(handle);
        })
        {
            IsBackground = true,
            Priority = ThreadPriority.BelowNormal
        };
        thread.Start();
        if (!thread.Join((int)timeoutMs))
        {
            return null;
        }
        return result;
    }

    private static string? RawQueryObjectName(nint handle)
    {
        var num = 1024;
        var num2 = Marshal.AllocHGlobal(num);
        var returnLength = 0;
        try
        {
            var num3 = ZwQueryObject(handle, 1, num2, num, ref returnLength);
            if (num3 != 0 && returnLength > num)
            {
                Marshal.FreeHGlobal(num2);
                num = returnLength;
                num2 = Marshal.AllocHGlobal(num);
                num3 = ZwQueryObject(handle, 1, num2, num, ref returnLength);
            }
            if (num3 == 0)
            {
                ObjectNameInformationObject objectNameInformationObject = Marshal.PtrToStructure<ObjectNameInformationObject>(num2);
                if (objectNameInformationObject.Name.Buffer != IntPtr.Zero && objectNameInformationObject.Name.Length > 0)
                {
                    return Marshal.PtrToStringUni(objectNameInformationObject.Name.Buffer, objectNameInformationObject.Name.Length / 2);
                }
            }
        }
        catch
        {
        }
        finally
        {
            if (num2 != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(num2);
            }
        }
        return null;
    }

    public static void CreateFileLink(string source, string target)
    {
        if (!CreateSymbolicLink(target, source, 0u))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    public static void CreateDirectoryLink(string source, string target)
    {
        if (CreateSymbolicLink(target, source, 1u))
        {
            return;
        }
        throw new Win32Exception(Marshal.GetLastWin32Error());
    }
}
