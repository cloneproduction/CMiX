using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Controls;
using CMiX.Studio.Avalonia.Views.Controls.Layer;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Toggles;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The add popup of a modifier panel does not close when the pointer goes away. Other popups do.
    public class ListCardModifierPopupTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private (Window Window, ToggleButton Toggle, Popup Popup) ShowWithOpenPopup(Action<ListCardModifier>? configure = null)
        {
            var manager = new ListCardModifier
            {
                Caption = "Add",
                AddContent = new TextBlock { Text = "Modifiers" },
                Width = 300,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            configure?.Invoke(manager);
            var window = windows.Add(new Window { Content = new StackPanel { Margin = new Thickness(0, 100, 0, 0), Children = { manager } }, Width = 1200, Height = 800 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var toggle = manager.GetVisualDescendants().OfType<ToggleButtonPopup>().First(p => p.Name == "addToggle");
            var popup = toggle.GetLogicalDescendants().OfType<Popup>().Single();
            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(popup.IsOpen);

            window.MouseMove(toggle.TranslatePoint(new Point(10, 10), window)!.Value);
            Dispatcher.UIThread.RunJobs();
            return (window, toggle, popup);
        }

        private static void MoveFarAway(Window window, ToggleButton toggle)
        {
            var left = toggle.TranslatePoint(new Point(0, 0), window)!.Value;
            window.MouseMove(new Point(left.X + toggle.Bounds.Width + 600, left.Y + 5));
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void TheAddPopup_StaysOpen_WhenThePointerGoesAway()
        {
            var (window, toggle, popup) = ShowWithOpenPopup();

            MoveFarAway(window, toggle);

            Assert.True(popup.IsOpen);
        }

        [AvaloniaFact]
        public void Press_OutsideTheAddPopup_ClosesIt()
        {
            var (window, toggle, popup) = ShowWithOpenPopup();
            var left = toggle.TranslatePoint(new Point(0, 0), window)!.Value;
            var outside = new Point(left.X + toggle.Bounds.Width + 600, left.Y + 5);

            window.MouseMove(outside);
            window.MouseDown(outside, MouseButton.Left);
            window.MouseUp(outside, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.False(popup.IsOpen);
        }

        [AvaloniaFact]
        public void MouseMove_AwayFromTheAddPopupWithAddClosesOnPointerAway_ClosesItLikeTheOthers()
        {
            var (window, toggle, popup) = ShowWithOpenPopup(manager => manager.AddClosesOnPointerAway = true);

            MoveFarAway(window, toggle);

            Assert.False(popup.IsOpen);
        }
    }
}
