using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.Styles
{
    // A click must not make the view scroll. A click gives focus to a control, and a pick selects a
    // list item. By default Avalonia scrolls to show both. The theme turns this off.
    public class ScrollStabilityTests
    {
        private static (Window window, ScrollViewer scroll, List<Button> buttons) ShowButtons(bool? bringIntoView = null)
        {
            var panel = new StackPanel();
            var buttons = Enumerable.Range(0, 20).Select(i => new Button { Content = "button " + i, Height = 50 }).ToList();
            foreach (var button in buttons)
                panel.Children.Add(button);

            var scroll = new ScrollViewer { Content = panel };
            if (bringIntoView.HasValue)
                scroll.BringIntoViewOnFocusChange = bringIntoView.Value;

            return (TestWindow.Show(scroll, 300, 200), scroll, buttons);
        }

        [AvaloniaFact]
        public void AControlBelowTheView_GettingFocus_DoesNotScrollTheView()
        {
            var (_, scroll, buttons) = ShowButtons();

            buttons[19].Focus();
            Dispatcher.UIThread.RunJobs();

            Assert.False(scroll.BringIntoViewOnFocusChange);
            Assert.Equal(0, scroll.Offset.Y);
        }

        [AvaloniaFact]
        public void BringIntoViewOnFocusChange_OnASingleScrollViewer_CanBeTurnedBackOn()
        {
            var (_, scroll, buttons) = ShowButtons(bringIntoView: true);

            buttons[19].Focus();
            Dispatcher.UIThread.RunJobs();

            Assert.True(scroll.Offset.Y > 0, "With the setting on, the view should scroll to the focused button. If it does not, the test above proves nothing.");
        }

        [AvaloniaFact]
        public void Select_InAListBox_ScrollsNeitherTheListNorTheViewAround()
        {
            var list = new ListBoxCMiX { Height = 120, ItemsSource = Enumerable.Range(0, 30).Select(i => "item " + i).ToList() };
            var outer = new ScrollViewer { Content = new StackPanel { Children = { new Button { Height = 300 }, list, new Button { Height = 300 } } } };
            TestWindow.Show(outer, 300, 400);

            list.SelectedIndex = 29;
            Dispatcher.UIThread.RunJobs();

            Assert.False(list.AutoScrollToSelectedItem);
            Assert.Equal(0, outer.Offset.Y);
        }

        [AvaloniaFact]
        public void Select_InAPlainListBox_DoesNotScroll()
        {
            var list = new ListBox { Height = 120, ItemsSource = new[] { "a", "b" } };
            TestWindow.Show(list, 300, 200);

            Assert.False(list.AutoScrollToSelectedItem);
        }

        [AvaloniaFact]
        public void Focus_ATextBox_StillScrollsItIntoView()
        {
            var box = new TextBox();
            TestWindow.Show(box, 300, 200);

            // The template of a text box binds its own setting, so the theme does not change it.
            Assert.True(ScrollViewer.GetBringIntoViewOnFocusChange(box));
        }
    }
}
