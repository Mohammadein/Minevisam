using System.Windows;

namespace Minevisam.UI;

/// <summary>The version, what happens to the user's data, and the licenses of what the app is made of.</summary>
public partial class AboutWindow : AppWindow
{
    private static AboutWindow? _open;

    public AboutWindow()
    {
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height;
        Version.Text = App.Name + Lang.T("، نسخهٔ ", ", version ") + typeof(App).Assembly.GetName().Version!.ToString(3);
        Privacy.Text = Read(Lang.T("privacy-windows.txt", "privacy-windows.en.txt"));
        Credits.Text = Read(Lang.T("credits.txt", "credits.en.txt"));
        // in the user's browser: the app itself does not go online
        Site.Click += (_, _) =>
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://mohammadhosseinjadidi.ir") { UseShellExecute = true })?.Dispose(); }
            catch (System.ComponentModel.Win32Exception) { }
        };
        More.Click += (_, _) =>
        {
            if (Licenses.Text.Length == 0) Licenses.Text = Read("licenses.txt");
            Licenses.Visibility = Licenses.IsVisible ? Visibility.Collapsed : Visibility.Visible;
        };
    }

    /// <summary>To be made again in another language.</summary>
    public static void Shut() => _open?.Close();

    public static void Open()
    {
        if (_open == null)
        {
            _open = new AboutWindow();
            _open.Closed += (_, _) => _open = null;
            _open.Show();
        }
        _open.Activate();
    }

    private static string Read(string file)
    {
        try { return File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "legal", file)).Trim(); }
        catch (IOException) { return ""; }
    }
}
