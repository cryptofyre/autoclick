using Windows.System;

namespace autoclick.Models;

public class HotkeyBinding
{
    public VirtualKey Key { get; set; }
    public bool Ctrl { get; set; }
    public bool Alt { get; set; }
    public bool Shift { get; set; }

    public uint GetModifiers()
    {
        uint mods = Interop.NativeMethods.MOD_NOREPEAT;
        if (Ctrl) mods |= Interop.NativeMethods.MOD_CONTROL;
        if (Alt) mods |= Interop.NativeMethods.MOD_ALT;
        if (Shift) mods |= Interop.NativeMethods.MOD_SHIFT;
        return mods;
    }

    public string DisplayName
    {
        get
        {
            var parts = new System.Collections.Generic.List<string>();
            if (Ctrl) parts.Add("Ctrl");
            if (Alt) parts.Add("Alt");
            if (Shift) parts.Add("Shift");
            parts.Add(Key.ToString());
            return string.Join(" + ", parts);
        }
    }
}
