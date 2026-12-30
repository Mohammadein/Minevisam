using System.Runtime.InteropServices;

namespace Minevisam.Core;

/// <summary>The sound in audio and video files, through Windows' own decoders (Media Foundation).</summary>
public static unsafe class Sound
{
    public sealed class Nothing() : IOException("no sound");

    [DllImport("mfplat.dll")] private static extern int MFStartup(uint version, uint flags);
    [DllImport("mfplat.dll")] private static extern int MFCreateMediaType(out nint t);
    [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)] private static extern int MFCreateSourceReaderFromURL(string url, nint attributes, out nint r);

    private const nint All = unchecked((int)0xFFFFFFFE), Audio = unchecked((int)0xFFFFFFFD), Whole = unchecked((int)0xFFFFFFFF);
    private const int NoStream = unchecked((int)0xC00D36B3);

    /// <summary>Gives the sound in pieces of a second, 16 kHz mono, and how far it is (0..1, or -1).</summary>
    public static void Read(string path, Func<bool> stopped, Action<float[], double> give)
    {
        if (Ogg(path, stopped, give)) return;
        Com.Check(MFStartup(0x20070, 1));
        Com.Check(MFCreateSourceReaderFromURL(path, 0, out var p));
        using var r = new Com(p);
        r.Call(4, All, 0);
        try { r.Call(4, Audio, 1); } catch (COMException e) when (e.HResult == NoStream) { throw new Nothing(); }

        Com.Check(MFCreateMediaType(out var tp));
        using (var t = new Com(tp))
        {
            void Set(string key, string value) { Guid k = new(key), v = new(value); t.Call(24, (nint)(&k), (nint)(&v)); }
            void Number(string key, int value) { Guid k = new(key); t.Call(21, (nint)(&k), value); }
            Set("48eba18e-f8c9-4687-bf11-0a74c9f96a8f", "73647561-0000-0010-8000-00aa00389b71"); // audio
            Set("f7e34c9a-42e8-4714-b74b-cb29d72c35e5", "00000003-0000-0010-8000-00aa00389b71"); // float
            Number("37e48bf5-645e-4c5b-89de-ada9e29b696a", 1);
            Number("5faeeae7-0290-4c31-9e8a-c534f68d9dba", 16000);
            Number("f2deb57f-40fa-4764-aa33-ed4f2d1ff669", 32);
            Number("322de230-9eeb-43bd-ab7a-ff412251541d", 4);
            Number("1aab75c8-cfef-451c-ab95-ac034b8e1731", 64000);
            r.Call(7, Audio, 0, t.P);
        }

        var length = 0L;
        try
        {
            Guid duration = new("6c990d33-bb8e-477a-8598-0d5d96fcd88a");
            var v = stackalloc long[3];
            r.Call(12, Whole, (nint)(&duration), (nint)v);
            length = v[1];
        }
        catch (COMException) { }

        var piece = new List<float>(20000);
        long at = 0;
        void Give() { give([.. piece], length > 0 ? Math.Clamp((double)at / length, 0, 1) : -1); piece.Clear(); }
        while (!stopped())
        {
            int stream, flags; long time; nint sample;
            Com.Check(((delegate* unmanaged<nint, uint, uint, int*, int*, long*, nint*, int>)(*(void***)r.P)[9])(r.P, unchecked((uint)Audio), 0, &stream, &flags, &time, &sample));
            using var s = new Com(sample);
            if (sample != 0)
            {
                at = time;
                using var b = s.Get(41);
                nint data; int n;
                b.Call(3, (nint)(&data), 0, (nint)(&n));
                piece.AddRange(new ReadOnlySpan<float>((void*)data, n / 4));
                b.Call(4);
                if (piece.Count >= 16000) Give();
            }
            if ((flags & 1) != 0) throw new IOException("read error");
            if ((flags & 2) != 0) break;
        }
        if (piece.Count > 0) Give();
    }

    /// <summary>Voice messages of Telegram and WhatsApp, which Windows does not read: Opus in Ogg. False: it is something else.</summary>
    private static bool Ogg(string path, Func<bool> stopped, Action<float[], double> give)
    {
        using var f = new BufferedStream(File.OpenRead(path), 1 << 16);
        var head = new byte[27];
        var table = new byte[255];
        Concentus.IOpusDecoder? opus = null;
        var packet = new List<byte>();
        var piece = new List<float>(20000);
        var pcm = new float[1920]; // 120 ms, the longest there is
        var (packets, skip) = (0, 0);
        while (!stopped() && f.ReadAtLeast(head, 27, false) == 27 && head.AsSpan(0, 4).SequenceEqual("OggS"u8))
        {
            var n = head[26];
            f.ReadExactly(table, 0, n);
            for (var i = 0; i < n; i++)
            {
                var part = new byte[table[i]];
                if (f.ReadAtLeast(part, part.Length, false) < part.Length) { n = 0; break; } // cut off
                packet.AddRange(part);
                if (table[i] == 255) continue; // goes on
                var p = packet.ToArray();
                packet.Clear();
                if (packets++ == 0)
                {
                    if (p.Length < 19 || !p.AsSpan(0, 8).SequenceEqual("OpusHead"u8)) return false;
                    opus = Concentus.OpusCodecFactory.CreateDecoder(16000, 1);
                    skip = BitConverter.ToUInt16(p, 10) / 3;
                }
                else if (packets > 2 && p.Length > 0)
                {
                    int got;
                    try { got = opus!.Decode(p, pcm, pcm.Length); } catch (Concentus.OpusException) { continue; } // one bad packet
                    var cut = Math.Min(skip, got);
                    skip -= cut;
                    piece.AddRange(pcm.AsSpan(cut, got - cut));
                }
                if (piece.Count < 16000) continue;
                give([.. piece], (double)f.Position / f.Length);
                piece.Clear();
            }
        }
        if (piece.Count > 0) give([.. piece], 1);
        return packets > 0;
    }
}
