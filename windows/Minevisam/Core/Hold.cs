using System.Runtime.InteropServices;

namespace Minevisam.Core;

/// <summary>
/// From the press of the shortcut until one of its keys is let go. For all other apps its Ctrl, Alt, Shift and Win are
/// let go at once, or what is written meanwhile would be commands; and the held key does not repeat into the text.
/// </summary>
internal sealed class Hold
{
    private delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] private static extern IntPtr SetWindowsHookEx(int id, HookProc p, IntPtr mod, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] private static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b);
    [DllImport("user32.dll")] private static extern bool PostThreadMessage(uint thread, uint msg, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string? name);
    [StructLayout(LayoutKind.Sequential)] private struct MSG { public IntPtr H; public uint M; public IntPtr W, L; public uint T; public int X, Y; }

    /// <summary>Left and right Shift, Ctrl, Alt, Win.</summary>
    private static readonly int[] Modifiers = [0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5, 0x5B, 0x5C];

    private readonly HookProc _proc;
    private readonly int _key;
    private readonly int[] _with;
    private readonly Action _released, _gone;
    private readonly ManualResetEventSlim _ready = new();
    private uint _thread;
    private int _over, _up, _end;

    /// <summary>Tests: keys sent with this mark count as the user's.</summary>
    internal static IntPtr TestMark = -1;

    /// <param name="released">The first of its keys was let go. Once, on any thread.</param>
    /// <param name="gone">The key itself was let go, too: until then it would repeat. Once, after the other.</param>
    public Hold(int key, Action released, Action gone)
    {
        (_key, _released, _gone, _proc) = (key, released, gone, OnKey);
        _with = [.. Modifiers.Where(IsDown)];
        new Thread(() =>
        {
            _thread = GetCurrentThreadId();
            var h = SetWindowsHookEx(13, _proc, GetModuleHandle(null), 0);
            _ready.Set();
            while (GetMessage(out _, IntPtr.Zero, 0, 0) > 0) { }
            UnhookWindowsHookEx(h);
        }) { IsBackground = true, Priority = ThreadPriority.Highest, Name = "held shortcut" }.Start();
        _ready.Wait(1000);
        if (_with.Length > 0) Typist.LetGo(_with);
        if (!IsDown(_key)) End(); // it was let go before anybody listened
    }

    private static bool IsDown(int k) => Native.GetAsyncKeyState(k) < 0;

    /// <summary>Now and then: the end of it may have been missed, as when the computer was locked meanwhile.</summary>
    public void Look() { if (IsDown(_key)) _up = 0; else if (++_up > 1) End(); }

    private void Over() { if (Interlocked.Exchange(ref _over, 1) == 0) _released(); }

    /// <summary>Also when the app closes.</summary>
    public void End()
    {
        Over();
        if (Interlocked.Exchange(ref _end, 1) != 0) return;
        _gone();
        PostThreadMessage(_thread, 0x12, IntPtr.Zero, IntPtr.Zero);
    }

    /// <summary>A key of the user went down or up. True: no app gets it.</summary>
    internal bool Took(int k, bool down)
    {
        if (k == _key)
        {
            if (!down) End();
            return down;
        }
        if (_over != 0 || !_with.Contains(k)) return false;
        if (!down) Over();
        return down;
    }

    private IntPtr OnKey(int code, IntPtr w, IntPtr l)
    {
        // KBDLLHOOKSTRUCT: key, scan code, flags (0x10: sent by a program), time, mark
        if (code == 0 && ((Marshal.ReadInt32(l, 8) & 0x10) == 0 || Marshal.ReadIntPtr(l, 16) == TestMark) && Took(Marshal.ReadInt32(l), w is 0x100 or 0x104)) return 1;
        return CallNextHookEx(IntPtr.Zero, code, w, l);
    }
}
