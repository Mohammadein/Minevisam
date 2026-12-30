using System.Runtime.InteropServices;

namespace Minevisam.Core;

/// <summary>Windows' own objects, called by the place of a method in their table: no library is needed for the few we use.</summary>
internal readonly unsafe struct Com(nint p) : IDisposable
{
    public readonly nint P = p;
    private void** Table => *(void***)P;

    public static void Check(int r) { if (r < 0) Marshal.ThrowExceptionForHR(r); }

    public void Call(int i) => Check(((delegate* unmanaged<nint, int>)Table[i])(P));
    public void Call(int i, nint a) => Check(((delegate* unmanaged<nint, nint, int>)Table[i])(P, a));
    public void Call(int i, nint a, nint b) => Check(((delegate* unmanaged<nint, nint, nint, int>)Table[i])(P, a, b));
    public void Call(int i, nint a, nint b, nint c) => Check(((delegate* unmanaged<nint, nint, nint, nint, int>)Table[i])(P, a, b, c));
    public void Call(int i, nint a, nint b, nint c, nint d) => Check(((delegate* unmanaged<nint, nint, nint, nint, nint, int>)Table[i])(P, a, b, c, d));
    public void Call(int i, nint a, nint b, nint c, nint d, nint e) => Check(((delegate* unmanaged<nint, nint, nint, nint, nint, nint, int>)Table[i])(P, a, b, c, d, e));
    /// <summary>What the last parameter gives back.</summary>
    public Com Get(int i) { nint o; Call(i, (nint)(&o)); return new(o); }
    public Com Get(int i, nint a) { nint o; Call(i, a, (nint)(&o)); return new(o); }
    public Com Get(int i, nint a, nint b) { nint o; Call(i, a, b, (nint)(&o)); return new(o); }

    public void Dispose() { if (P != 0) Marshal.Release(P); }
}
