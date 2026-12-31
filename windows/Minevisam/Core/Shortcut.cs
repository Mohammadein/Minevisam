using System.Windows.Input;

namespace Minevisam.Core;

/// <summary>A system-wide key combination.</summary>
public sealed class Shortcut(IntPtr window) : IDisposable
{
    private const int Id = 0xB1;
    private static uint _mod, _vk;

    /// <summary>"Ctrl+Shift+Space": keys to hold, and one key by its name in WPF, or a letter or digit. Vk 0: there is no such key.</summary>
    internal static (uint Mod, uint Vk) Read(string keys)
    {
        uint mod = 0, vk = 0;
        foreach (var k in keys.Split('+'))
            switch (k)
            {
                case "Ctrl": mod |= 2; break;
                case "Alt": mod |= 1; break;
                case "Shift": mod |= 4; break;
                case "Win": mod |= 8; break;
                case [>= '0' and <= '9' or >= 'A' and <= 'Z']: vk = k[0]; break;
                default: vk = Enum.TryParse<Key>(k, out var key) ? (uint)KeyInterop.VirtualKeyFromKey(key) : 0; break;
            }
        return (mod, vk);
    }

    /// <summary>What is held and pressed now, as <see cref="Read"/> reads it.</summary>
    internal static string Write(ModifierKeys held, Key key)
    {
        var all = new List<string>();
        if (held.HasFlag(ModifierKeys.Control)) all.Add("Ctrl");
        if (held.HasFlag(ModifierKeys.Alt)) all.Add("Alt");
        if (held.HasFlag(ModifierKeys.Shift)) all.Add("Shift");
        if (held.HasFlag(ModifierKeys.Windows)) all.Add("Win");
        all.Add(key is >= Key.D0 and <= Key.D9 ? $"{(char)('0' + (key - Key.D0))}" : key == Key.PageDown ? "PageDown" : key == Key.Return ? "Return" : key.ToString());
        return string.Join('+', all);
    }

    internal static bool OnlyHeld(Key k) => k is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.CapsLock or Key.NumLock or Key.None or Key.DeadCharProcessed;

    /// <summary>Whether it takes away nothing that people need for writing, or in every other app.</summary>
    internal static bool Free(string keys)
    {
        var (mod, vk) = Read(keys);
        if (vk == 0) return false;
        if (vk is >= 0x70 and <= 0x87) return !(mod == 1 && vk == 0x73); // F keys, but for Alt+F4
        // Ctrl+C and the like; Alt opens menus, Win belongs to Windows
        return int.PopCount((int)mod) >= 2 && !(mod is 5 or 6 or 9 or 10 && vk is 0x09 or 0x1B) || mod == 2 && vk == 0x20;
    }

    /// <summary>False: another app already uses it.</summary>
    public bool Set(string keys)
    {
        Native.UnregisterHotKey(window, Id);
        (_mod, _vk) = keys is "—" or "" ? (0, 0) : Read(keys);
        return _vk == 0 ? keys is "—" or "" : Native.RegisterHotKey(window, Id, _mod | 0x4000, _vk); // no repeat while held
    }

    /// <summary>This key, now, is the shortcut. Any thread.</summary>
    public static bool IsPressed(int vk)
    {
        static uint Held(int k, uint m) => Native.GetAsyncKeyState(k) < 0 ? m : 0;
        return vk == _vk && (Held(0x11, 2) | Held(0x12, 1) | Held(0x10, 4) | Held(0x5B, 8) | Held(0x5C, 8)) == _mod;
    }

    public static bool IsOurs(IntPtr id) => id == Id;
    public void Dispose() => Native.UnregisterHotKey(window, Id);
}
