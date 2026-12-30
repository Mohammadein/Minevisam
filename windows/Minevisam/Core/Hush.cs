using System.Runtime.InteropServices;

namespace Minevisam.Core;

/// <summary>
/// Music and videos stop while somebody speaks, and go on after it. Asks Windows' own media controls; called by hand,
/// as the library for it would add 25 MB to the app.
/// </summary>
internal sealed unsafe class Hush
{
    [DllImport("combase.dll", CharSet = CharSet.Unicode)] private static extern int WindowsCreateString(string s, int n, out IntPtr h);
    [DllImport("combase.dll")] private static extern int WindowsDeleteString(IntPtr h);
    [DllImport("combase.dll")] private static extern int RoGetActivationFactory(IntPtr name, in Guid iid, out IntPtr f);

    // places in the tables of functions, as in Windows.Media.winmd
    private const int RequestAsync = 6, GetSessions = 7, GetAt = 6, Size = 7, GetPlaybackInfo = 9, TryPlayAsync = 10, TryPauseAsync = 11, PlaybackStatus = 7, AsyncStatus = 7, GetResults = 8, Playing = 4;

    private static readonly Guid Statics = new("2050c4ee-11a0-57de-aed7-c97c70338245"), AsyncInfo = new("00000036-0000-0000-C000-000000000046");

    private readonly List<IntPtr> _paused = [];
    private Task _work = Task.CompletedTask;

    public void Start() => Next(() =>
    {
        Resume();
        Sessions((s, status) =>
        {
            if (status != Playing) return;
            Marshal.Release(Get(s, TryPauseAsync));
            Marshal.AddRef(s);
            _paused.Add(s);
        });
    });

    public void Stop() => Next(Resume);

    /// <summary>Waits for what was asked, at the end of the app.</summary>
    public void Wait() => _work.Wait(1000);

    private void Resume()
    {
        foreach (var s in _paused)
        {
            try { Marshal.Release(Get(s, TryPlayAsync)); } catch (COMException) { } // that app is closed
            Marshal.Release(s);
        }
        _paused.Clear();
    }

    private void Next(Action a) => _work = _work.ContinueWith(_ => { try { a(); } catch (Exception e) { App.Log(e); } }, TaskScheduler.Default);

    /// <summary>Everything that plays or could play now, with its state.</summary>
    internal static void Sessions(Action<IntPtr, int> each)
    {
        const string name = "Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager";
        Marshal.ThrowExceptionForHR(WindowsCreateString(name, name.Length, out var h));
        IntPtr factory = 0, manager = 0, list = 0;
        try
        {
            Marshal.ThrowExceptionForHR(RoGetActivationFactory(h, Statics, out factory));
            manager = Result(Get(factory, RequestAsync));
            list = Get(manager, GetSessions);
            var n = Number(list, Size);
            for (var i = 0; i < n; i++)
            {
                IntPtr s;
                Marshal.ThrowExceptionForHR(((delegate* unmanaged<IntPtr, uint, IntPtr*, int>)Slot(list, GetAt))(list, (uint)i, &s));
                try
                {
                    var info = Get(s, GetPlaybackInfo);
                    var status = Number(info, PlaybackStatus);
                    Marshal.Release(info);
                    each(s, status);
                }
                finally { Marshal.Release(s); }
            }
        }
        finally
        {
            WindowsDeleteString(h);
            foreach (var p in new[] { list, manager, factory }) if (p != 0) Marshal.Release(p);
        }
    }

    private static void* Slot(IntPtr o, int i) => (*(void***)o)[i];

    private static IntPtr Get(IntPtr o, int slot)
    {
        IntPtr r;
        Marshal.ThrowExceptionForHR(((delegate* unmanaged<IntPtr, IntPtr*, int>)Slot(o, slot))(o, &r));
        return r != 0 ? r : throw new COMException("nothing returned");
    }

    private static int Number(IntPtr o, int slot)
    {
        int r;
        Marshal.ThrowExceptionForHR(((delegate* unmanaged<IntPtr, int*, int>)Slot(o, slot))(o, &r));
        return r;
    }

    private static IntPtr Result(IntPtr operation)
    {
        Marshal.ThrowExceptionForHR(Marshal.QueryInterface(operation, AsyncInfo, out var info));
        try
        {
            for (var i = 0; Number(info, AsyncStatus) == 0; i++)
            {
                if (i == 200) throw new COMException("no answer");
                Thread.Sleep(5);
            }
            return Get(operation, GetResults);
        }
        finally { Marshal.Release(info); Marshal.Release(operation); }
    }
}
