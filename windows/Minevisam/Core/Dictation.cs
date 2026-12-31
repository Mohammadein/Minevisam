using System.Collections.Concurrent;

namespace Minevisam.Core;

public sealed class NoMicrophone(Exception e) : Exception(e.Message, e);

/// <summary>One recording: audio goes to the recognizer on a worker thread, text comes out as events.</summary>
public sealed class Dictation
{
    private readonly BlockingCollection<float[]> _queue = new();
    private readonly IAudioSource _source;
    private readonly Func<Speech, Engine.Session> _open;
    private readonly Speech _speech;
    private readonly System.Text.StringBuilder _final = new();
    private int _stopped;

    /// <summary>(final text so far, text that may still change). Worker thread.</summary>
    public event Action<string, string>? Text;
    /// <summary>The newest sound. Audio thread.</summary>
    public event Action<float[]>? Sound;
    /// <summary>All text is final; the error message, or null. Worker thread.</summary>
    public event Action<string, Exception?>? Done;

    public Dictation(IAudioSource source, Func<Speech, Engine.Session> open, Speech speech) => (_source, _open, _speech) = (source, open, speech);

    public void Start()
    {
        _source.Start(b =>
        {
            Sound?.Invoke(b);
            try { _queue.Add(b); } catch (InvalidOperationException) { }
        });
        new Thread(Work) { IsBackground = true, Priority = ThreadPriority.AboveNormal, Name = "recognizer" }.Start();
    }

    /// <summary>The same, without waiting for the microphone; <see cref="Done"/> tells if there is none.</summary>
    public void StartSoon()
    {
        new Thread(Work) { IsBackground = true, Priority = ThreadPriority.AboveNormal, Name = "recognizer" }.Start();
        Task.Run(() =>
        {
            try { _source.Start(b => { Sound?.Invoke(b); try { _queue.Add(b); } catch (InvalidOperationException) { } }); }
            catch (Exception e) { _silent = new NoMicrophone(e); Stop(); }
        });
    }

    private volatile Exception? _silent;

    /// <summary>Ends the recording; <see cref="Done"/> follows once the last words are ready.</summary>
    public void Stop()
    {
        if (Interlocked.Exchange(ref _stopped, 1) != 0) return;
        Task.Run(() => { try { _source.Dispose(); } finally { _queue.CompleteAdding(); } });
    }

    private void Work()
    {
        Exception? error = null;
        try
        {
            Engine.FullSpeed(true);
            using var s = _open(_speech);
            foreach (var first in _queue.GetConsumingEnumerable())
            {
                var block = first;
                if (_queue.Count > 0)
                {
                    // behind (the model was loading, or a slow moment): take all there is at once
                    var all = new List<float>(first);
                    while (all.Count < 16000 && _queue.TryTake(out var more)) all.AddRange(more);
                    block = all.ToArray();
                }
                Give(s.Push(block));
            }
            Give(s.Finish());
        }
        catch (Exception e)
        {
            error = e;
            Stop();
        }
        finally { Engine.FullSpeed(false); }
        Done?.Invoke(_final.ToString(), _silent ?? error);
    }

    private void Give(Update u)
    {
        if (!u.Changed) return;
        _final.Length -= Math.Min(u.Back, _final.Length);
        _final.Append(u.Commit);
        Text?.Invoke(_final.ToString(), u.Partial);
    }
}
