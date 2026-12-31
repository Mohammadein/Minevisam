using System.Text.Json;
using System.Windows;

namespace Minevisam.UI;

/// <summary>One subject of the help. The texts are design/help.json, the same as on the website; the videos are only there.</summary>
internal sealed record Help(string Id, string Title, string[] Paragraphs)
{
    public string Icon => Id switch
    {
        "start" => "download", "denied" or "offline" => "lock", "language" => "speech", "look" => "size",
        _ => Glyph.Has(Id) ? Id : "help",
    };

    public const string Site = "https://minevisamapp.ir/#help/windows", Intro = "https://minevisamapp.ir/#intro";
    public string Address => Site + "/" + Id;

    /// <summary>What somebody new should see before the rest.</summary>
    public bool First => Id is "button" or "menu";

    public static IReadOnlyList<Help> All
    {
        get
        {
            using var file = Application.GetResourceStream(new Uri("pack://application:,,,/help.json")).Stream;
            using var all = JsonDocument.Parse(file);
            return [.. all.RootElement.GetProperty("windows").EnumerateArray().Select(t =>
            {
                var words = t.GetProperty(Lang.En ? "en" : "fa").EnumerateArray().Select(p => p.GetString()!.Replace("ه‌ی ", "هٔ ")).ToArray();
                return new Help(t.GetProperty("id").GetString()!, words[0], words[1..]);
            })];
        }
    }
}
