using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.Styles
{
    // The frame of the active area. CMiXTheme frames the BorderPositioned with the name surface of a .focuspanel: white while the
    // panel has the class active, subtle under the pointer, else the outline of a panel. The keyboard focus changes nothing.
    public class FocusLookTests
    {
        private static (Panel Panel, Border Surface, TextBox Inside) ShowPanel()
        {
            var inside = new TextBox();
            var surface = new BorderPositioned { Name = "surface", Child = inside };
            var panel = new Panel { Classes = { "focuspanel" } };
            panel.Children.Add(surface);
            TestWindow.Show(panel, 300, 200);
            return (panel, surface, inside);
        }

        private static Color ColorOf(Border surface) => ((ISolidColorBrush)surface.BorderBrush!).Color;

        [AvaloniaFact]
        public void Frame_TheClassActive_ShowsTheActiveFrameAndTheFocusChangesNothing()
        {
            var (panel, surface, inside) = ShowPanel();

            inside.Focus();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Tokens.Color("OutlinePanelBrush"), ColorOf(surface));

            panel.Classes.Add("active");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Tokens.Color("OutlineActiveBrush"), ColorOf(surface));
        }

        [AvaloniaFact]
        public void Frame_PointerOver_ShowsTheHoverFrameAndTheActiveFrameWins()
        {
            var (panel, surface, _) = ShowPanel();

            ((IPseudoClasses)panel.Classes).Set(":pointerover", true);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Tokens.Color("OutlineHoverBrush"), ColorOf(surface));

            panel.Classes.Add("active");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Tokens.Color("OutlineActiveBrush"), ColorOf(surface));
        }
    }
}
