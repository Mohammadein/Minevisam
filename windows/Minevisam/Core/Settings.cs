using System.Text.Json;
using Microsoft.Win32;

namespace Minevisam.Core;

public sealed class Settings
{
    public string AppLanguage { get; set; } = "fa";        // of the app itself: fa, en
    public string Theme { get; set; } = "";                // "" as Windows, light, dark
    public bool History { get; set; } = true;              // keeps what was said
    public string Language { get; set; } = "fa";           // of the speech: fa, en
    public bool Accurate { get; set; }                     // the larger Persian-only model
    public bool English { get; set; } = true;              // known English words in Latin letters
    /// <summary>Known English words that are to stay in Persian letters.</summary>
    public HashSet<string> PersianWords { get; set; } = [];
    public string Words { get; set; } = "";                // the user's own, one per line: "figma" or "figma = فیگما"
    public bool Punctuation { get; set; } = true;
    public bool Lines { get; set; } = true;                // «خط جدید» starts a new line
    public bool Marks { get; set; }                        // «ویرگول» writes a comma
    public string Digits { get; set; } = "";               // "" as heard, fa, latin
    public bool Doubts { get; set; }                       // files in Persian are read by both models, and the words they do not agree on get a colour
    public bool Saving { get; set; }                       // less work for the processor
    public bool LiveTyping { get; set; } = true;
    public bool Hush { get; set; } = true;                 // music stops while speaking
    public bool AlwaysShow { get; set; }
    public double Scale { get; set; } = 1;                 // of the button
    public double Opacity { get; set; } = 0.5;           // while nothing happens
    public bool Translate { get; set; }                    // the button writes in the other language
    // the menu around the button: what is off is not there, and with nothing on there is no menu
    public bool MenuCopy { get; set; } = true;
    public bool MenuAgain { get; set; } = true;            // what was said last, once more
    public bool MenuPhrases { get; set; } = true;
    public bool MenuLanguage { get; set; } = true;
    public bool MenuTranslate { get; set; }                // these two are off at first since 3.4, so that the menu begins with four
    public bool MenuShare { get; set; }
    public List<string> Phrases { get; set; } = [];        // that the user says a lot; "" is a free place
    public bool Greets { get; set; } = true;               // the microphone moves: it comes in, does something by itself now and then, changes its shape
    public bool Slim { get; set; } = true;                 // the button is a small line and not a circle
    public bool SlimMoves { get; set; } = true;            // and that line is drawn when it comes, and a wave runs along it now and then
    public bool LiveDoubts { get; set; } = true;           // what was just said in Persian is read once more, and doubtful words are shown beside the button
    public List<string> HiddenApps { get; set; } = [];     // process names
    public string Shortcut { get; set; } = "Ctrl+Shift+Space";
    public string HoldShortcut { get; set; } = ToHold;     // another one: it listens for as long as this is held
    public const string ToHold = "Alt+Shift+Space";
    public int StopAfterSilence { get; set; } = 30;        // seconds; 0: never
    public double? X { get; set; }                         // centre of the button, in WPF units
    public double? Y { get; set; }
    public bool Welcomed { get; set; }
    public int Since { get; set; }                         // the version (24: 2.4) whose defaults it has

    public const int MostPhrases = 5;
    /// <summary>Always so many, free ones too.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string[] AllPhrases
    {
        get => [.. (Phrases ?? []).Concat(Enumerable.Repeat("", MostPhrases)).Take(MostPhrases).Select(p => p ?? "")];
        set => Phrases = [.. value];
    }

    /// <summary>There is something in the menu of the button.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Menu => MenuCopy || MenuAgain || MenuPhrases || MenuLanguage || MenuTranslate || MenuShare;

    public string Model => Accurate && Language == "fa" ? "fa" : "en-fa";

    /// <summary>For recordings of others: they do not speak to the app.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string PlainStyle => string.Join(' ', Style.Split(' ').Except(["lines", "marks"]));

    /// <summary>For the translation, which needs whole sentences.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string MarkedStyle => string.Join(' ', Style.Split(' ').Except(["nopunct"]));

    public Speech Speech(string style) => new(Model, Language, Saving, English, string.Join('\n', PersianWords.Select(w => "-" + w).Prepend(Words).Where(l => l.Length > 0)), style);

    /// <summary>For files: in Persian the Persian-only model makes fewer mistakes, and nobody waits for each word.</summary>
    public Speech FileSpeech() => Speech(PlainStyle + " file") with { Model = Language == "fa" ? "fa" : Model };

    /// <summary>As the recognizer reads it.</summary>
    public string Style => string.Join(' ', new[] { Punctuation ? "" : "nopunct", Lines ? "lines" : "", Marks ? "marks" : "", Digits == "latin" || Language == "fa" ? Digits : "" }.Where(s => s.Length > 0));

    /// <summary>Set by tests, so that they leave the user's settings alone.</summary>
    public static string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Minevisam");
    private static string FilePath => Path.Combine(Folder, "settings.json");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    /// <summary>The app had other names before: take over the settings of the latest one, once.</summary>
    public static void TakeOver(string oldFolder)
    {
        try
        {
            var old = Path.Combine(oldFolder, "settings.json");
            if (File.Exists(FilePath) || !File.Exists(old)) return;
            Directory.CreateDirectory(Folder);
            File.Copy(old, FilePath);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public static Settings Load()
    {
        Settings s;
        try { s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new(); }
        catch { s = new(); }
        // until 2.3 the button covered fully unless told otherwise
        if (s.Since < 24 && s.Opacity == 1) s.Opacity = 0.5;
        // from 3.0 on it is a small line, unless the circle is chosen again
        if (s.Since < 30) s.Slim = true;
        // new in 3.1: who has turned all of the menu off gets none
        if (s.Since < 31 && !(s.MenuCopy || s.MenuPhrases || s.MenuLanguage || s.MenuTranslate || s.MenuShare)) s.MenuAgain = false;
        // until 3.3 all of the menu was on: whoever has chosen for themselves keeps it as it is
        if (s.Since < 34 && s.MenuCopy && s.MenuAgain && s.MenuPhrases && s.MenuLanguage && s.MenuTranslate && s.MenuShare) s.MenuTranslate = s.MenuShare = false;
        s.Since = 34;
        return s;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(FilePath + ".new", JsonSerializer.Serialize(this, Json));
            File.Move(FilePath + ".new", FilePath, true);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    // ------------------------------------------------------------------ start with Windows

    private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static bool AutoStart
    {
        get { using var k = Registry.CurrentUser.OpenSubKey(Run); return k?.GetValue("Minevisam") != null; }
        set
        {
            using var k = Registry.CurrentUser.CreateSubKey(Run);
            if (value) k.SetValue("Minevisam", $"\"{Environment.ProcessPath}\" --background");
            else k.DeleteValue("Minevisam", false);
        }
    }
}
