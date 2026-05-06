using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using autoclick.Interop;
using autoclick.Models;

namespace autoclick.Services;

internal static class MouseService
{
    public static void MoveTo(int x, int y)
    {
        NativeMethods.SetCursorPos(x, y);
    }

    public static (int X, int Y) GetPosition()
    {
        NativeMethods.GetCursorPos(out var pt);
        return (pt.X, pt.Y);
    }

    public static void Click(MouseButton button)
    {
        var (down, up) = GetButtonFlags(button);

        var inputs = new[]
        {
            NativeMethods.CreateMouseInput(down),
            NativeMethods.CreateMouseInput(up)
        };

        NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
    }

    public static void DoubleClick(MouseButton button)
    {
        Click(button);
        Click(button);
    }

    public static void MouseDown(MouseButton button)
    {
        var (down, _) = GetButtonFlags(button);
        var inputs = new[] { NativeMethods.CreateMouseInput(down) };
        NativeMethods.SendInput(1, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
    }

    public static void MouseUp(MouseButton button)
    {
        var (_, up) = GetButtonFlags(button);
        var inputs = new[] { NativeMethods.CreateMouseInput(up) };
        NativeMethods.SendInput(1, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
    }

    public static async Task HoldClick(MouseButton button, int durationMs, CancellationToken ct)
    {
        MouseDown(button);
        try
        {
            await Task.Delay(durationMs, ct);
        }
        finally
        {
            MouseUp(button);
        }
    }

    public static async Task PerformClick(ClickAction action, CancellationToken ct)
    {
        if (!action.UseCurrentPosition)
            MoveTo(action.X, action.Y);

        switch (action.Type)
        {
            case ClickType.Single:
                Click(action.Button);
                break;
            case ClickType.Double:
                DoubleClick(action.Button);
                break;
            case ClickType.Hold:
                await HoldClick(action.Button, action.HoldDurationMs, ct);
                break;
        }
    }

    private static (uint down, uint up) GetButtonFlags(MouseButton button) => button switch
    {
        MouseButton.Left => (NativeMethods.MOUSEEVENTF_LEFTDOWN, NativeMethods.MOUSEEVENTF_LEFTUP),
        MouseButton.Right => (NativeMethods.MOUSEEVENTF_RIGHTDOWN, NativeMethods.MOUSEEVENTF_RIGHTUP),
        MouseButton.Middle => (NativeMethods.MOUSEEVENTF_MIDDLEDOWN, NativeMethods.MOUSEEVENTF_MIDDLEUP),
        _ => (NativeMethods.MOUSEEVENTF_LEFTDOWN, NativeMethods.MOUSEEVENTF_LEFTUP)
    };
}
