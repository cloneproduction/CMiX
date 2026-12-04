using Avalonia;
using Avalonia.Styling;
using Avalonia.Themes.Simple;
using CMiX.UI.Themes;
using Material.Icons.Avalonia;

namespace CMiX.UI.Tests.Support
{
    // A test application that has only what an application needs to use CMiX.UI: a base theme,
    // the icon styles and CMiXTheme. A control that needs more than this fails in these tests.
    public class TestApp : Application
    {
        public override void Initialize()
        {
            RequestedThemeVariant = ThemeVariant.Dark;
            Styles.Add(new SimpleTheme());
            Styles.Add(new MaterialIconStyles(null));
            Styles.Add(new CMiXTheme());
            CMiX.UI.Popups.OutsideClick.Install();
            CMiX.UI.Popups.PopupPressDrag.Install();
            CMiX.UI.Popups.PopupMove.Install();
            CMiX.UI.Interaction.CancelOnRightClick.InstallForEveryTextBox();
        }
    }
}
