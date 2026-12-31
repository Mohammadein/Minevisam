using System.Runtime.InteropServices;

namespace Minevisam.Core;

/// <summary>
/// Writes the text into the app the user is in, as if typed. While the recognizer still changes its mind, the last
/// words are corrected with Backspace; as soon as the user types, clicks or switches windows, what is written stays
/// and only new words follow. Never types into a window other than the one dictation started in.
/// </summary>
public sealed class Typist : IDisposable
{
    private readonly IntPtr _target;
    private readonly bool _live;
    private readonly Func<bool> _secret;
    private readonly UserInput _user;
    private string[] _before = [];         // the last full text, to see which words have settled
    private List<string> _typed = [];      // words written since the caret was last known
    private int _skip;                     // words before those: written for good
    private string _cur = "";              // exactly what those words look like in the field
    private bool _glue = true;             // no space before the next word (start of the text, or after Enter)

    public bool TypedAnything { get; private set; }

    /// <param name="secret">Whether the user is where a password goes: nothing is written there.</param>
    public Typist(IntPtr target, bool live, Func<int, int, bool> isOurButton, Func<bool> secret, Func<int, bool>? isOurKey = null)
    {
        (_target, _live, _secret) = (target, live, secret);
        _user = new UserInput(isOurButton, isOurKey ?? (_ => false));
    }

    public static string[] Words(string s) => s.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>A new line is a word of its own, with no spaces around it.</summary>
    public static string Join(IEnumerable<string> words)
    {
        var s = new System.Text.StringBuilder();
        foreach (var w in words)
        {
            if (s.Length > 0 && s[^1] != '\n' && w[0] != '\n') s.Append(' ');
            s.Append(w);
        }
        return s.ToString();
    }

    /// <summary>The recognizer's text as it is read.</summary>
    public static string Plain(string s) => Join(Words(s)).Trim();

    /// <summary>For the clipboard and files of Windows.</summary>
    public static string Lines(string s) => s.Replace("\n", "\r\n");

    /// <summary>Brings the field up to date. False: it could not be done now (another window is in front).</summary>
    public bool Show(string final, string partial, bool last = false)
    {
        var done = Words(final);
        var all = Words(final + partial);
        var settled = done.Length;
        if (_live && !last)
            while (settled < all.Length && settled < _before.Length && all[settled] == _before[settled]) settled++;
        _before = all;
        if (last) settled = done.Length;

        if (Native.GetForegroundWindow() != _target || _secret())
        {
            Leave(false);
            return false;
        }
        if (_user.TakeMoved(out var enter)) Leave(enter);

        // words already written that the text still has are not taken back just because they were not repeated yet
        var kept = _skip + _typed.Count;
        if (!last && kept > settled && kept <= all.Length && _typed.SequenceEqual(all[_skip..kept])) settled = kept;

        var words = settled > _skip ? all[_skip..settled] : [];
        var want = Join(words);
        if (want.Length > 0 && !_glue && want[0] != '\n') want = " " + want;
        if (want == _cur) return true;
        if (!Put(want)) return false;
        _typed = [.. words];
        TypedAnything |= want.Length > 0;
        return true;
    }

    /// <summary>Changes the end of what is in the field, from the first letter that is not the same.</summary>
    private bool Put(string want)
    {
        if (!WaitForModifiers()) return false;
        var same = 0;
        while (same < want.Length && same < _cur.Length && want[same] == _cur[same]) same++;
        if (same > 0 && char.IsHighSurrogate(want[same - 1])) same--;
        var back = 0;
        for (var i = same; i < _cur.Length; i++) if (!char.IsLowSurrogate(_cur[i])) back++;
        Send(back, want[same..]);
        _cur = want;
        return true;
    }

    /// <summary>After <see cref="Finish"/>: the end of the text that can still be changed.</summary>
    public string Tail => _cur.Trim();

    /// <summary>The user has done nothing since, and is still there.</summary>
    public bool Untouched => !_user.HasMoved && Native.GetForegroundWindow() == _target && !_secret();

    /// <summary>Another text in the place of <see cref="Tail"/>.</summary>
    public bool Rewrite(string text)
    {
        if (!Untouched) return false;
        var at = _cur.IndexOf(Tail, StringComparison.Ordinal);
        return Put(_cur[..at] + text + _cur[(at + Tail.Length)..]);
    }

    /// <summary>All text is final. Returns what could not be written ("" if all was).</summary>
    public string Finish(string final)
    {
        var ok = Show(final, "", true);
        if (ok)
        {
            if (TypedAnything && !_cur.EndsWith('\n') && Native.GetForegroundWindow() == _target) { Send(0, " "); _cur += " "; }
            return "";
        }
        return Join(Words(final).Skip(_skip)).Trim();
    }

    /// <summary>The caret may be anywhere now: what is written is final.</summary>
    private void Leave(bool enter)
    {
        _skip += _typed.Count;
        if (_typed.Count > 0) _glue = _cur.EndsWith('\n');
        if (enter) _glue = true;
        _typed = [];
        _cur = "";
    }

    /// <summary>With Ctrl or Alt down (the shortcut that started this) letters would be commands.</summary>
    internal static bool WaitForModifiers()
    {
        for (var i = 0; i < 60; i++)
        {
            if (!new[] { 0x10, 0x11, 0x12, 0x5B, 0x5C }.Any(k => Native.GetAsyncKeyState(k) < 0)) return true;
            Thread.Sleep(25);
        }
        return false;
    }

    // ------------------------------------------------------------------ SendInput

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT { public uint Type; public KEYBDINPUT Ki; private readonly long _pad; }
    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT { public ushort Vk, Scan; public uint Flags, Time; public IntPtr Extra; }
    [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint n, INPUT[] i, int size);

    private const uint KEYUP = 2, UNICODE = 4;
    private const ushort VK_BACK = 8, VK_RETURN = 0x0D, VK_SHIFT = 0x10;

    private void Send(int back, string text) => Send(_target, back, text);

    /// <summary>A key, with another one held down before it: Ctrl and A, for one.</summary>
    internal static void Press(params ushort[] keys)
    {
        INPUT Key(ushort k, uint flags) => new() { Type = 1, Ki = new KEYBDINPUT { Vk = k, Flags = flags } };
        INPUT[] all = [.. keys.Select(k => Key(k, 0)), .. keys.Reverse().Select(k => Key(k, KEYUP))];
        SendInput((uint)all.Length, all, Marshal.SizeOf<INPUT>());
    }

    /// <summary>For Windows and all apps these are up, whatever the user's fingers do.</summary>
    internal static void LetGo(int[] keys)
    {
        INPUT Key(int k, uint flags) => new() { Type = 1, Ki = new KEYBDINPUT { Vk = (ushort)k, Flags = flags | (k is 0xA3 or 0xA5 or 0x5B or 0x5C ? 1u : 0) } };
        // a key that means nothing comes first: Alt or Win alone would open a menu, Ctrl and Shift alone change the keyboard's language
        INPUT[] all = [Key(0xE8, 0), Key(0xE8, KEYUP), .. keys.Select(k => Key(k, KEYUP))];
        SendInput((uint)all.Length, all, Marshal.SizeOf<INPUT>());
    }

    /// <summary>Types into this window, as long as it is in front.</summary>
    internal static void Send(IntPtr target, int back, string text)
    {
        var keys = new List<INPUT>((back + text.Length) * 2);
        void Key(ushort vk, ushort scan, uint flags)
        {
            keys.Add(new INPUT { Type = 1, Ki = new KEYBDINPUT { Vk = vk, Scan = scan, Flags = flags } });
            keys.Add(new INPUT { Type = 1, Ki = new KEYBDINPUT { Vk = vk, Scan = scan, Flags = flags | KEYUP } });
        }
        for (var i = 0; i < back; i++) Key(VK_BACK, 0, 0);
        foreach (var c in text)
        {
            if (c != '\n') { Key(0, c, UNICODE); continue; }
            // Enter alone would send the message in a chat
            keys.Add(new INPUT { Type = 1, Ki = new KEYBDINPUT { Vk = VK_SHIFT } });
            Key(VK_RETURN, 0, 0);
            keys.Add(new INPUT { Type = 1, Ki = new KEYBDINPUT { Vk = VK_SHIFT, Flags = KEYUP } });
        }
        // small portions: some apps lose keys when hundreds arrive at once
        for (var i = 0; i < keys.Count; i += 40)
        {
            if (Native.GetForegroundWindow() != target) return;
            var part = keys.GetRange(i, Math.Min(40, keys.Count - i)).ToArray();
            SendInput((uint)part.Length, part, Marshal.SizeOf<INPUT>());
            if (i + 40 < keys.Count) Thread.Sleep(4);
        }
    }

    public void Dispose() => _user.Dispose();

    // ------------------------------------------------------------------ the user's own keys and clicks

    /// <summary>Notices that the user pressed a key or clicked (nothing about which is kept, except Enter).</summary>
    private sealed class UserInput : IDisposable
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

        private readonly HookProc _key, _mouse;
        private readonly Func<int, int, bool> _isOurs;
        private readonly Func<int, bool> _isOurKey;
        private readonly ManualResetEventSlim _up = new();
        private uint _thread;
        private int _moved; // 1: moved, 2: moved by Enter

        public UserInput(Func<int, int, bool> isOurs, Func<int, bool> isOurKey)
        {
            (_isOurs, _isOurKey) = (isOurs, isOurKey);
            _key = OnKey;
            _mouse = OnMouse;
            new Thread(() =>
            {
                _thread = GetCurrentThreadId();
                var mod = GetModuleHandle(null);
                var k = SetWindowsHookEx(13, _key, mod, 0);
                var m = SetWindowsHookEx(14, _mouse, mod, 0);
                _up.Set();
                while (GetMessage(out _, IntPtr.Zero, 0, 0) > 0) { }
                UnhookWindowsHookEx(k);
                UnhookWindowsHookEx(m);
            }) { IsBackground = true, Priority = ThreadPriority.Highest, Name = "input watch" }.Start();
            _up.Wait(1000);
        }

        public bool HasMoved => _moved != 0;

        public bool TakeMoved(out bool enter)
        {
            var m = Interlocked.Exchange(ref _moved, 0);
            enter = m == 2;
            return m != 0;
        }

        private IntPtr OnKey(int code, IntPtr w, IntPtr l)
        {
            if (code == 0 && (w == 0x100 || w == 0x104))
            {
                var vk = Marshal.ReadInt32(l);
                var injected = (Marshal.ReadInt32(l, 8) & 0x10) != 0;
                var modifier = vk is >= 0x10 and <= 0x12 or >= 0xA0 and <= 0xA5 or 0x5B or 0x5C or 0x14;
                if (!injected && !modifier && !_isOurKey(vk)) Interlocked.Exchange(ref _moved, vk == 0x0D ? 2 : 1);
            }
            return CallNextHookEx(IntPtr.Zero, code, w, l);
        }

        private IntPtr OnMouse(int code, IntPtr w, IntPtr l)
        {
            if (code == 0 && (w == 0x201 || w == 0x204 || w == 0x207) && !_isOurs(Marshal.ReadInt32(l), Marshal.ReadInt32(l, 4)))
                Interlocked.Exchange(ref _moved, 1);
            return CallNextHookEx(IntPtr.Zero, code, w, l);
        }

        public void Dispose() => PostThreadMessage(_thread, 0x12, IntPtr.Zero, IntPtr.Zero);
    }
}
