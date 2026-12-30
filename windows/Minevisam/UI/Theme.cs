using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace Minevisam.UI;

/// <summary>The app's few colors, light or dark as Windows is.</summary>
internal static class Theme
{
    private static readonly (string Name, string Light, string Dark)[] Colors =
    [
        ("Bg", "#FFFFFF", "#0E1512"), ("Fg", "#0E1512", "#F3F7F4"), ("Mut", "#55635C", "#A3B1A9"), ("Rule", "#DCE4DF", "#26332C"),
        ("Off", "#7F8D85", "#6F7E76"), ("Pill", "#0E1512", "#1A2520"), ("Hover", "#EDF2EF", "#1A2520"), ("Bad", "#B3261E", "#FF8A80"), ("Doubt", "#9A5700", "#F2B65C"), ("Done", "#158347", "#3CC27A"),
    ];

    public static bool IsDark { get; private set; }
    private static string _wanted = "";

    /// <param name="wanted">light, dark, or "" as Windows is.</param>
    public static void Set(string wanted)
    {
        _wanted = wanted;
        Apply(Dark);
    }

    public static void Follow(string wanted)
    {
        Set(wanted);
        SystemEvents.UserPreferenceChanged += (_, e) =>
        {
            if (e.Category == UserPreferenceCategory.General) Application.Current?.Dispatcher.BeginInvoke(() => Apply(Dark));
        };
    }

    private static bool Dark
    {
        get
        {
            if (_wanted.Length > 0) return _wanted == "dark";
            using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue("AppsUseLightTheme") is 0;
        }
    }

    public static void Apply(bool dark)
    {
        IsDark = dark;
        foreach (var (name, light, night) in Colors) Application.Current.Resources[name] = Line.Frozen((Color)ColorConverter.ConvertFromString(dark ? night : light));
    }
}
