namespace Minevisam.Core;

/// <summary>A system-wide key combination.</summary>
public sealed class Shortcut(IntPtr window) : IDisposable
{
    private const int Id = 0xB1;
    public static readonly string[] Choices = ["Ctrl+Shift+Space", "Ctrl+Alt+Space", "Ctrl+Alt+D", "F8", "F9", "—"];

    /// <summary>False: another app already uses it.</summary>
    public bool Set(string keys)
    {
        Native.UnregisterHotKey(window, Id);
        if (keys is "—" or "") return true;
        uint mod = 0x4000, vk = 0; // no repeat while held
        foreach (var k in keys.Split('+'))
            switch (k)
            {
                case "Ctrl": mod |= 2; break;
                case "Alt": mod |= 1; break;
                case "Shift": mod |= 4; break;
                case "Space": vk = 0x20; break;
                case ['F', .. var n] when int.TryParse(n, out var f): vk = (uint)(0x6F + f); break;
                default: vk = k[0]; break;
            }
        return Native.RegisterHotKey(window, Id, mod, vk);
    }

    public static bool IsOurs(IntPtr id) => id == Id;
    public void Dispose() => Native.UnregisterHotKey(window, Id);
}
