using System.Windows;
using System.Windows.Input;

namespace Minevisam.UI;

/// <summary>A window with the app's own title bar (its look is in App.xaml).</summary>
public class AppWindow : Window
{
    public AppWindow()
    {
        FlowDirection = Lang.Flow;
        SetResourceReference(StyleProperty, "AppWindow");
        CommandBindings.Add(new CommandBinding(SystemCommands.CloseWindowCommand, (_, _) => Close()));
        CommandBindings.Add(new CommandBinding(SystemCommands.MinimizeWindowCommand, (_, _) => SystemCommands.MinimizeWindow(this)));
    }
}
