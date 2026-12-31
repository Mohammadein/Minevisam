using System.Runtime.InteropServices;
using System.Text;

namespace Minevisam.Core;

/// <summary>Windows calls used by more than one class.</summary>
internal static class Native
{
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("kernel32.dll")] private static extern uint SetThreadExecutionState(uint flags);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] public static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] public static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int height, uint flags);
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);

    [StructLayout(LayoutKind.Sequential)] private struct GUITHREADINFO { public int Size, Flags; public IntPtr Active, Focus, Capture, Menu, Move, Caret; public int L, T, R, B; }
    [DllImport("user32.dll")] private static extern bool GetGUIThreadInfo(uint thread, ref GUITHREADINFO i);

    /// <summary>Whether this window has a caret of Windows' own: somebody writes there.</summary>
    public static bool HasCaret(IntPtr h)
    {
        var i = new GUITHREADINFO { Size = Marshal.SizeOf<GUITHREADINFO>() };
        return GetGUIThreadInfo(GetWindowThreadProcessId(h, out _), ref i) && i.Caret != 0;
    }

    [StructLayout(LayoutKind.Sequential)] private struct CURSORINFO { public int Size, Flags; public IntPtr Cursor; public POINT At; }
    [DllImport("user32.dll")] private static extern bool GetCursorInfo(ref CURSORINFO i);
    [DllImport("user32.dll")] private static extern IntPtr LoadCursor(IntPtr mod, IntPtr name);
    private static readonly IntPtr Beam = LoadCursor(0, 32513);

    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(POINT p);

    /// <summary>The mouse is over the button, or something else of ours.</summary>
    public static bool OverOurs() => GetCursorPos(out var p) && IsOurs(WindowFromPoint(p));

    /// <summary>The mouse is over text.</summary>
    public static bool OverText()
    {
        var i = new CURSORINFO { Size = Marshal.SizeOf<CURSORINFO>() };
        return GetCursorInfo(ref i) && i.Cursor == Beam;
    }

    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }

    public const int GWL_EXSTYLE = -20;
    public const long WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOOLWINDOW = 0x80;
    public const int WM_HOTKEY = 0x0312;

    public static string ClassName(IntPtr h)
    {
        var s = new StringBuilder(128);
        GetClassName(h, s, s.Capacity);
        return s.ToString();
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    public static string Title(IntPtr h)
    {
        var s = new StringBuilder(256);
        GetWindowText(h, s, s.Capacity);
        return s.ToString();
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowEx(IntPtr p, IntPtr after, string? c, string? t);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] private static extern void keybd_event(byte vk, byte scan, uint flags, IntPtr extra);

    /// <summary>For the self-test: puts the test page's window in front.</summary>
    public static void BringTestWindow(string title)
    {
        for (var h = FindWindowEx(0, 0, null, null); h != 0; h = FindWindowEx(0, h, null, null))
        {
            if (!IsWindowVisible(h) || !Title(h).StartsWith(title)) continue;
            keybd_event(0x87, 0, 0, 0); // F24: Windows lets the app that got the last key change the front window
            keybd_event(0x87, 0, 2, 0);
            SetForegroundWindow(h);
            return;
        }
    }

    /// <summary>The computer does not go to sleep by itself in the middle of the work; the screen may go off. Always from the same thread.</summary>
    public static void StayAwake(bool on) => SetThreadExecutionState(on ? 0x80000001 : 0x80000000);

    public static bool IsOurs(IntPtr h)
    {
        GetWindowThreadProcessId(h, out var pid);
        return pid == Environment.ProcessId;
    }

    /// <summary>The desktop, the taskbar and the like: nothing there takes text.</summary>
    public static bool IsShell(IntPtr h) =>
        h == IntPtr.Zero || ClassName(h) is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd";
}
