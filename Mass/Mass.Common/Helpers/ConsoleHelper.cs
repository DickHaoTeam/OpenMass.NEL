using System;
using System.Runtime.InteropServices;

namespace Mass.Common.Helpers;

public static class ConsoleHelper
{
    [DllImport("kernel32.dll")]
    private static extern nint GetConsoleWindow();

    [DllImport("user32.dll")]
    private static extern int SetWindowLongPtr(nint hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll")]
    private static extern int GetWindowLongPtr(nint hWnd, int nIndex);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint GetStdHandle(int hConsoleHandle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetCurrentConsoleFontEx(nint hConsoleOutput, bool bMaximumWindow,
        ref CONSOLE_FONT_INFO_EX lpConsoleCurrentFontEx);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetCurrentConsoleFontEx(nint hConsoleOutput, bool bMaximumWindow,
        ref CONSOLE_FONT_INFO_EX lpConsoleCurrentFontEx);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetConsoleMode(nint hConsoleHandle, out uint mode);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetConsoleMode(nint hConsoleHandle, uint mode);

    public static void DisabledSizeMode()
    {
        if (EnvironmentHelper.Platform != OSPlatform.Windows) return;
        try
        {
            var consoleWindow = GetConsoleWindow();
            SetWindowLongPtr(consoleWindow, -16, GetWindowLongPtr(consoleWindow, -16) & -262145 & -65537);
        }
        catch
        {
        }
    }

    public static void SetFontSize(short x = 8, short y = 16)
    {
        if (!(EnvironmentHelper.Platform != OSPlatform.Windows))
        {
            var stdHandle = GetStdHandle(-11);
            CONSOLE_FONT_INFO_EX lpConsoleCurrentFontEx = default;
            lpConsoleCurrentFontEx.cbSize = (uint)Marshal.SizeOf(lpConsoleCurrentFontEx);
            GetCurrentConsoleFontEx(stdHandle, false, ref lpConsoleCurrentFontEx);
            if (lpConsoleCurrentFontEx.dwFontSize.X != x || lpConsoleCurrentFontEx.dwFontSize.Y != y)
            {
                lpConsoleCurrentFontEx.dwFontSize = new COORD
                {
                    X = x,
                    Y = y
                };
                SetCurrentConsoleFontEx(stdHandle, false, ref lpConsoleCurrentFontEx);
            }
        }
    }

    public static void DisableQuickEditMode()
    {
        if (!(EnvironmentHelper.Platform != OSPlatform.Windows))
            try
            {
                var stdHandle = GetStdHandle(-10);
                GetConsoleMode(stdHandle, out var mode);
                mode &= 0xFFFFFFBFu;
                SetConsoleMode(stdHandle, mode);
            }
            catch
            {
            }
    }

    public static void SetSize(int width = 160, int height = 40)
    {
        if (!OperatingSystem.IsWindows()) return;
        try
        {
            Console.WindowWidth = Console.LargestWindowWidth < width ? Console.LargestWindowWidth : width;
            Console.WindowHeight = Console.LargestWindowHeight < height ? Console.LargestWindowHeight : height;
        }
        catch
        {
        }
    }

    public static void SetTitle(string title)
    {
        if (!(EnvironmentHelper.Platform != OSPlatform.Windows))
            try
            {
                Console.Title = title;
            }
            catch
            {
            }
    }

    public static void Init(bool isDevelopment = false)
    {
        if (!isDevelopment && !(EnvironmentHelper.Platform != OSPlatform.Windows))
        {
            DisabledSizeMode();
            SetFontSize();
            SetSize();
            SetTitle("Mass Local Server");
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct CONSOLE_FONT_INFO_EX
    {
        public uint cbSize;

        public uint nFont;

        public COORD dwFontSize;

        public int FontFamily;

        public int FontWeight;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string FaceName;
    }

    private struct COORD
    {
        public short X;

        public short Y;
    }
}
