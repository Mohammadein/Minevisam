using System.Runtime.InteropServices;

namespace Minevisam.Core;

/// <summary>Windows' own window for sharing: the user chooses there to which app the text goes. Called by hand, as in <see cref="Hush"/>.</summary>
internal static unsafe class Share
{
    [DllImport("combase.dll", CharSet = CharSet.Unicode)] private static extern int WindowsCreateString(string s, int n, out IntPtr h);
    [DllImport("combase.dll")] private static extern int WindowsDeleteString(IntPtr h);
    [DllImport("combase.dll")] private static extern int RoGetActivationFactory(IntPtr name, in Guid iid, out IntPtr f);
    [DllImport("combase.dll")] private static extern int RoActivateInstance(IntPtr name, out IntPtr o);

    // places in the tables of functions, as in Windows.ApplicationModel.winmd and shobjidl_core.h
    private const int GetForWindow = 3, ShowForWindow = 4, AddRequested = 6, Request = 6, Data = 6, Properties = 7, SetText = 16, SetTitle = 7;
    private static readonly Guid Interop = new("3A3DCD6C-3EAB-43DC-BCDE-45671CE800C8"), Manager = new("A5CAEE9B-8708-49D1-8D36-67D25A8DA00C"),
        Handler = new("ec6f9cc8-46d0-5e0e-b4d2-7d7773ae37a0"), Unknown = new("00000000-0000-0000-C000-000000000046"), Agile = new("94ea2b94-e9cc-49e0-c0ff-ee64ca8f5b90");

    private static string _text = "", _title = "";
    private static IntPtr _handler;

    /// <summary>Over this window of ours, which has to be in front. On the window's thread.</summary>
    public static void Open(IntPtr window, string text, string title)
    {
        (_text, _title) = (text, title);
        IntPtr interop = 0, manager = 0;
        try
        {
            interop = Factory("Windows.ApplicationModel.DataTransfer.DataTransferManager", Interop);
            var iid = Manager;
            Marshal.ThrowExceptionForHR(((delegate* unmanaged<IntPtr, IntPtr, Guid*, IntPtr*, int>)Slot(interop, GetForWindow))(interop, window, &iid, &manager));
            long token;
            Marshal.ThrowExceptionForHR(((delegate* unmanaged<IntPtr, IntPtr, long*, int>)Slot(manager, AddRequested))(manager, Asked(), &token));
            Marshal.ThrowExceptionForHR(((delegate* unmanaged<IntPtr, IntPtr, int>)Slot(interop, ShowForWindow))(interop, window));
        }
        finally { foreach (var p in new[] { manager, interop }) if (p != 0) Marshal.Release(p); }
    }

    /// <summary>Puts the text into what Windows hands on.</summary>
    private static void Fill(IntPtr package)
    {
        Say(package, SetText, _text);
        var properties = Get(package, Properties);
        try { Say(properties, SetTitle, _title); } finally { Marshal.Release(properties); }
    }

    /// <summary>Tests: whether a package gets the text and the title, without showing anything.</summary>
    internal static string Try(string text, string title)
    {
        (_text, _title) = (text, title);
        const string name = "Windows.ApplicationModel.DataTransfer.DataPackage";
        Marshal.ThrowExceptionForHR(WindowsCreateString(name, name.Length, out var h));
        IntPtr o = 0, package = 0, properties = 0;
        try
        {
            Marshal.ThrowExceptionForHR(RoActivateInstance(h, out o));
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(o, new Guid("61EBF5C7-EFEA-4346-9554-981D7E198FFE"), out package));
            Fill(package);
            properties = Get(package, Properties);
            var s = Get(properties, 6);
            var got = Marshal.PtrToStringUni(WindowsGetStringRawBuffer(s, out _))!;
            WindowsDeleteString(s);
            Marshal.Release(Factory("Windows.ApplicationModel.DataTransfer.DataTransferManager", Interop));
            var handler = Asked();
            foreach (var g in new[] { Handler, Unknown, Agile }) { Marshal.ThrowExceptionForHR(Marshal.QueryInterface(handler, g, out var q)); Marshal.Release(q); }
            return got;
        }
        finally
        {
            WindowsDeleteString(h);
            foreach (var p in new[] { properties, package, o }) if (p != 0) Marshal.Release(p);
        }
    }
    [DllImport("combase.dll")] private static extern IntPtr WindowsGetStringRawBuffer(IntPtr h, out uint n);

    // ------------------------------------------------------------------ the answer to "what is shared?": one object, never freed

    private static IntPtr Asked()
    {
        if (_handler != 0) return _handler;
        var table = (IntPtr*)NativeMemory.Alloc(4, (nuint)sizeof(IntPtr));
        table[0] = (IntPtr)(delegate* unmanaged<IntPtr, Guid*, IntPtr*, int>)&Query;
        table[1] = table[2] = (IntPtr)(delegate* unmanaged<IntPtr, uint>)&Count;
        table[3] = (IntPtr)(delegate* unmanaged<IntPtr, IntPtr, IntPtr, int>)&Invoke;
        var o = (IntPtr**)NativeMemory.Alloc((nuint)sizeof(IntPtr));
        *o = table;
        return _handler = (IntPtr)o;
    }

    [UnmanagedCallersOnly] private static uint Count(IntPtr o) => 1;

    [UnmanagedCallersOnly]
    private static int Query(IntPtr o, Guid* iid, IntPtr* r)
    {
        var known = *iid == Handler || *iid == Unknown || *iid == Agile;
        *r = known ? o : 0;
        return known ? 0 : unchecked((int)0x80004002);
    }

    [UnmanagedCallersOnly]
    private static int Invoke(IntPtr o, IntPtr sender, IntPtr args)
    {
        IntPtr request = 0, package = 0;
        try
        {
            request = Get(args, Request);
            package = Get(request, Data);
            Fill(package);
        }
        catch (Exception e) { App.Log(e); }
        finally { foreach (var p in new[] { package, request }) if (p != 0) Marshal.Release(p); }
        return 0;
    }

    // ------------------------------------------------------------------ small things

    private static IntPtr Factory(string name, Guid iid)
    {
        Marshal.ThrowExceptionForHR(WindowsCreateString(name, name.Length, out var h));
        try
        {
            Marshal.ThrowExceptionForHR(RoGetActivationFactory(h, iid, out var f));
            return f;
        }
        finally { WindowsDeleteString(h); }
    }

    private static void* Slot(IntPtr o, int i) => (*(void***)o)[i];

    private static IntPtr Get(IntPtr o, int slot)
    {
        IntPtr r;
        Marshal.ThrowExceptionForHR(((delegate* unmanaged<IntPtr, IntPtr*, int>)Slot(o, slot))(o, &r));
        return r != 0 ? r : throw new COMException("nothing returned");
    }

    private static void Say(IntPtr o, int slot, string s)
    {
        Marshal.ThrowExceptionForHR(WindowsCreateString(s, s.Length, out var h));
        try { Marshal.ThrowExceptionForHR(((delegate* unmanaged<IntPtr, IntPtr, int>)Slot(o, slot))(o, h)); } finally { WindowsDeleteString(h); }
    }
}
