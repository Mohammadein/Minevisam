using System.Diagnostics;
using System.Windows.Automation;

namespace Minevisam.Core;

public enum FieldKind { None, Text, Password }

/// <summary>Knows whether the user is in a text field, in any app.</summary>
public sealed class FocusWatcher : IDisposable
{
    // chat apps that do not always tell Windows about their text field
    private static readonly HashSet<string> Chats = new(StringComparer.OrdinalIgnoreCase)
    {
        "Telegram", "AyuGram", "64Gram", "WhatsApp", "WhatsApp.Root", "Discord", "Slack", "Signal", "Viber", "ms-teams", "Eitaa", "Bale", "Rubika", "Soroush",
    };

    public volatile FieldKind Field = FieldKind.None;
    /// <summary>The app does not say what has the focus: it may take text or not.</summary>
    public volatile bool Vague = true;
    public event Action? Changed;
    /// <summary>The window that was in front when the field was looked at.</summary>
    public IntPtr Window { get; private set; }
    private int _looking;

    /// <summary>Not every window tells that it has the focus now: ask.</summary>
    public void Look()
    {
        if (Interlocked.Exchange(ref _looking, 1) != 0) return;
        Task.Run(() =>
        {
            try { See(AutomationElement.FocusedElement); }
            catch (Exception e) { Debug.WriteLine(e); Vague = true; Set(FieldKind.None); }
            finally { _looking = 0; }
        });
    }

    public FocusWatcher() => Task.Run(() =>
    {
        try
        {
            Automation.AddAutomationFocusChangedEventHandler(OnFocus);
            See(AutomationElement.FocusedElement);
        }
        catch (Exception e) { Debug.WriteLine(e); }
    });

    private void OnFocus(object sender, AutomationFocusChangedEventArgs e) => See(sender as AutomationElement);

    private void See(AutomationElement? e)
    {
        var k = Kind(e);
        var vague = false;
        if (k == FieldKind.None)
            try { vague = e == null || e.Current.ControlType is var t && (t == ControlType.Window || t == ControlType.Pane || t == ControlType.Custom); }
            catch { vague = true; }
        Vague = vague;
        Set(k);
    }

    private void Set(FieldKind k)
    {
        Window = Native.GetForegroundWindow();
        if (Field == k) return;
        Field = k;
        Changed?.Invoke();
    }

    private static FieldKind Kind(AutomationElement? e)
    {
        try
        {
            if (e == null) return FieldKind.None;
            var i = e.Current;
            if (i.IsPassword) return FieldKind.Password;
            if (!i.IsEnabled) return FieldKind.None;
            var type = i.ControlType;
            var value = e.TryGetCurrentPattern(ValuePattern.Pattern, out var v) ? (ValuePattern)v : null;
            if (type == ControlType.Edit) return value?.Current.IsReadOnly == true ? FieldKind.None : FieldKind.Text;
            if (type == ControlType.Document) return value is { Current.IsReadOnly: false } || (value == null && e.TryGetCurrentPattern(TextPattern.Pattern, out _)) ? FieldKind.Text : FieldKind.None;
            if (type == ControlType.ComboBox) return value is { Current.IsReadOnly: false } ? FieldKind.Text : FieldKind.None;
            // rich editors in web pages (contenteditable) come as groups or custom elements. Chromium gives those without
            // role="textbox" (Telegram Web, for one) no value at all, only text that says it is not read-only.
            if (type != ControlType.Group && type != ControlType.Custom) return FieldKind.None;
            return value is { Current.IsReadOnly: false } || (value == null && HasEditableText(e)) ? FieldKind.Text : FieldKind.None;
        }
        catch { return FieldKind.None; } // the element is gone, or its app does not answer
    }

    private static bool HasEditableText(AutomationElement e) =>
        e.TryGetCurrentPattern(TextPattern.Pattern, out var t) && ((TextPattern)t).DocumentRange.GetAttributeValue(TextPattern.IsReadOnlyAttribute) is false;

    private static (IntPtr Window, string App) _last = (0, "");

    public static bool IsChatApp(IntPtr window) => Chats.Contains(App(window));

    /// <summary>The name of the process a window belongs to, or "".</summary>
    public static string App(IntPtr window)
    {
        if (_last.Window != window) _last = (window, Ask(window));
        return _last.App;
    }

    private static string Ask(IntPtr window)
    {
        try
        {
            Native.GetWindowThreadProcessId(window, out var pid);
            using var p = Process.GetProcessById((int)pid);
            return p.ProcessName;
        }
        catch { return ""; }
    }

    public void Dispose()
    {
        try { Automation.RemoveAutomationFocusChangedEventHandler(OnFocus); } catch { }
    }
}
