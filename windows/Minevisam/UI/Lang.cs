using System.Windows;
using System.Windows.Markup;

namespace Minevisam.UI;

/// <summary>The language of the app itself (not of the speech): Persian, or English.</summary>
public static class Lang
{
    public static bool En { get; private set; }
    public static FlowDirection Flow => En ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
    public static string T(string fa, string en) => En ? en : fa;

    /// <summary>Windows that are open keep the language they were made in.</summary>
    public static void Set(string language)
    {
        En = language == "en";
        // for the title bar's template, which is made only once
        Application.Current.Resources["CloseText"] = T("بستن", "Close");
        Application.Current.Resources["MinimizeText"] = T("کوچک کردن", "Minimize");
    }
}

/// <summary>A text in XAML: {ui:T 'فارسی', 'English'}.</summary>
public sealed class TExtension(string fa, string en) : MarkupExtension
{
    public override object ProvideValue(IServiceProvider p) => Lang.T(fa, en);
}
