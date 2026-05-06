using System;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using WinRT.Interop;

namespace autoclick.Helpers;

internal static class WindowHelper
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    private static readonly IntPtr HWND_TOPMOST = new(-1);
    private static readonly IntPtr HWND_NOTOPMOST = new(-2);
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOSIZE = 0x0001;

    public static void SetAlwaysOnTop(Window window, bool topmost)
    {
        var hwnd = WindowNative.GetWindowHandle(window);
        SetWindowPos(hwnd, topmost ? HWND_TOPMOST : HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE);
    }

    public static void DisableRoundedCorners(Window window)
    {
        var hwnd = WindowNative.GetWindowHandle(window);
        var pref = Interop.NativeMethods.DWMWCP_DONOTROUND;
        Interop.NativeMethods.DwmSetWindowAttribute(hwnd, Interop.NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref pref, sizeof(int));
    }

    public static IntPtr GetHwnd(Window window)
    {
        return WindowNative.GetWindowHandle(window);
    }
}
