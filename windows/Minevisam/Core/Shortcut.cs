using System.Windows.Input;

namespace Minevisam.Core;

/// <summary>The two system-wide key combinations: one to press, to start and to stop, and one to hold while speaking.</summary>
public sealed class Shortcut(IntPtr window) : IDisposable
{
    private const int Id = 0xB1; // and the next one to hold
    private static readonly (uint Mod, uint Vk)[] Now = new (uint, uint)[2];
    private static volatile bool _held;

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
    public bool Set(bool hold, string keys)
    {
        var k = hold ? 1 : 0;
        Native.UnregisterHotKey(window, Id + k);
        var (mod, vk) = Now[k] = keys is "—" or "" ? (0, 0) : Read(keys);
        return vk == 0 ? keys is "—" or "" : Native.RegisterHotKey(window, Id + k, mod | 0x4000, vk); // no repeat while held
    }

    /// <summary>The one to hold was just pressed: from now until it is let go.</summary>
    internal static Hold Hold(Action released, Action gone)
    {
        _held = true;
        return new Hold((int)Now[1].Vk, released, () => { _held = false; gone(); });
    }

    /// <summary>This key, now, is one of them. Any thread.</summary>
    public static bool IsPressed(int vk)
    {
        if (_held && vk == Now[1].Vk) return true;
        static uint Held(int k, uint m) => Native.GetAsyncKeyState(k) < 0 ? m : 0;
        return Now.Any(n => n.Vk == vk) && Now.Contains((Held(0x11, 2) | Held(0x12, 1) | Held(0x10, 4) | Held(0x5B, 8) | Held(0x5C, 8), (uint)vk));
    }

    public static bool IsOurs(IntPtr id) => id == Id || id == Id + 1;
    public static bool IsHold(IntPtr id) => id == Id + 1;
    public void Dispose() { Native.UnregisterHotKey(window, Id); Native.UnregisterHotKey(window, Id + 1); }
}
