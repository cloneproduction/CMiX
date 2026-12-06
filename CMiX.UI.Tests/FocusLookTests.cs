using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The mark of the keyboard focus: the focus frame of a panel.
    public class FocusLookTests
    {
        // CMiXTheme has the panel focus frame: the BorderPositioned with the name surface of a .focuspanel is white only while the
        // panel has the keyboard focus.

        private static (Border Surface, TextBox Inside, Button Outside) ShowPanel()
        {
            var inside = new TextBox();
            var surface = new BorderPositioned { Name = "surface", Child = inside };
            var panel = new Panel { Classes = { "focuspanel" } };
            panel.Children.Add(surface);

            var outside = new Button { Content = "Other" };
            var root = new StackPanel();
            root.Children.Add(panel);
            root.Children.Add(outside);
            TestWindow.Show(root, 300, 200);
            return (surface, inside, outside);
        }

        [AvaloniaFact]
        public void FocusFrame_FocusInAndOut_ShowsTheWhiteFrameOnlyWithTheFocus()
        {
            var (surface, inside, outside) = ShowPanel();

            outside.Focus();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Tokens.Color("OutlinePanelBrush"), ((ISolidColorBrush)surface.BorderBrush!).Color);

            inside.Focus();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Tokens.Color("OutlinePanelActiveBrush"), ((ISolidColorBrush)surface.BorderBrush!).Color);
            Assert.Equal(Colors.White, ((ISolidColorBrush)surface.BorderBrush!).Color);
        }
    }
}
