using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.Styles
{
    // A control that gets the focus from the keyboard draws no dashed line around itself. CMiXTheme turns off the default adorner of the SimpleTheme.
    public class FocusAdornerTests
    {
        [AvaloniaFact]
        public void Focus_ByTheKeyboard_ShowsNoAdorner()
        {
            var button = new Button { Content = "Button" };
            var combo = new ComboBox { ItemsSource = new[] { "One", "Two" } };
            var window = TestWindow.Show(new StackPanel { Children = { button, combo } }, 300, 200);
            var layer = AdornerLayer.GetAdornerLayer(button)!;

            foreach (var control in new Control[] { button, combo })
            {
                control.Focus(NavigationMethod.Tab);
                Dispatcher.UIThread.RunJobs();

                Assert.Same(control, window.FocusManager!.GetFocusedElement());
                Assert.Empty(layer.Children);
            }
        }
    }
}
