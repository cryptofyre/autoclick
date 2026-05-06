using System;
using System.Collections.Generic;
using autoclick.Interop;
using autoclick.Models;
using Microsoft.UI.Xaml;
using Windows.System;
using WinRT.Interop;

namespace autoclick.Services;

internal sealed class HotkeyService : IDisposable
{
    public static HotkeyService? Instance { get; private set; }

    private readonly IntPtr _hwnd;
    private readonly NativeMethods.SUBCLASSPROC _subclassProc;
    private readonly Dictionary<int, Action> _callbacks = new();
    private int _nextId = 1;
    private bool _disposed;

    public HotkeyService(Window window)
    {
        Instance = this;
        _hwnd = WindowNative.GetWindowHandle(window);
        _subclassProc = WndProc;
        NativeMethods.SetWindowSubclass(_hwnd, _subclassProc, 0, 0);
    }

    public int Register(HotkeyBinding binding, Action callback)
    {
        var id = _nextId++;
        if (NativeMethods.RegisterHotKey(_hwnd, id, binding.GetModifiers(), (uint)binding.Key))
        {
            _callbacks[id] = callback;
            return id;
        }
        return -1;
    }

    public void Unregister(int id)
    {
        if (_callbacks.Remove(id))
            NativeMethods.UnregisterHotKey(_hwnd, id);
    }

    public void UnregisterAll()
    {
        foreach (var id in _callbacks.Keys)
            NativeMethods.UnregisterHotKey(_hwnd, id);
        _callbacks.Clear();
    }

    private nint WndProc(IntPtr hWnd, uint uMsg, nuint wParam, nint lParam, nuint uIdSubclass, nuint dwRefData)
    {
        if (uMsg == NativeMethods.WM_HOTKEY)
        {
            var id = (int)wParam;
            if (_callbacks.TryGetValue(id, out var callback))
                callback.Invoke();
        }
        return NativeMethods.DefSubclassProc(hWnd, uMsg, wParam, lParam);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        UnregisterAll();
        NativeMethods.RemoveWindowSubclass(_hwnd, _subclassProc, 0);
    }
}
