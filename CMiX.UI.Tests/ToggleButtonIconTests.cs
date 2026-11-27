using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The icon toggles (power, eye) look the same: a dim icon while off, a lit icon while on.
    public class ToggleButtonPowerTests
    {
        private static (Window window, ToggleButton toggle) Show(string theme = "ToggleButtonPower")
        {
            var toggle = new ToggleButton { Theme = Tokens.Theme(theme) };
            return (TestWindow.Show(toggle, 200, 100), toggle);
        }

        private static Border Box(Control toggle) => toggle.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "border");

        private static AppIcon Icon(Control toggle) => toggle.GetVisualDescendants().OfType<AppIcon>().Single();

        [AvaloniaFact]
        public void Show_ThePowerTheme_ShowsThePowerIcon()
        {
            var (_, toggle) = Show();

            Assert.Equal("Power", Icon(toggle).IconKey);
        }

        [AvaloniaFact]
        public void TheEye_ShowsTheOpenEyeWhileOff_AndTheClosedEyeWhileOn()
        {
            var (_, toggle) = Show("ToggleButtonVisibility");
            Assert.Equal("Visible", Icon(toggle).IconKey);

            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("NotVisible", Icon(toggle).IconKey);
        }

        [AvaloniaTheory]
        [InlineData("ToggleButtonIcon")]
        [InlineData("ToggleButtonPower")]
        [InlineData("ToggleButtonVisibility")]
        public void Show_AnIconToggleThatIsOff_RestsAtTheActionOpacity(string theme)
        {
            var (_, toggle) = Show(theme);

            Assert.Equal(Tokens.Get<double>("OpacityIconAction"), Icon(toggle).Opacity);
            Assert.Equal(Tokens.Color("ForegroundBrush"), ((ISolidColorBrush)Icon(toggle).Foreground!).Color);
        }

        [AvaloniaTheory]
        [InlineData("ToggleButtonPower")]
        public void WhileOn_TheIconRestsAtTheActionOpacity_InTheSameColorAsWhileOff(string theme)
        {
            var (_, toggle) = Show(theme);

            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Tokens.Get<double>("OpacityIconAction"), Icon(toggle).Opacity);
            Assert.Equal(Tokens.Color("ForegroundBrush"), ((ISolidColorBrush)Icon(toggle).Foreground!).Color);
        }

        // A value on the template element would beat every style, so a style of the application could not change the opacity,
        // and the on and hover states of the theme would not show either.
        [AvaloniaTheory]
        [InlineData("ToggleButtonPower")]
        [InlineData("ToggleButtonVisibility")]
        public void TheOpacityOfAnIconToggle_IsAStyle_NotALocalValue(string theme)
        {
            var (_, toggle) = Show(theme);

            toggle.Styles.Add(new Style(x => x.OfType<ToggleButton>().Template().OfType<AppIcon>().Name("icon"))
            {
                Setters = { new Setter(Visual.OpacityProperty, 0.123) }
            });
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(0.123, Icon(toggle).Opacity);
        }

        [AvaloniaFact]
        public void Hover_TheEye_LightsTheIcon()
        {
            var (window, toggle) = Show("ToggleButtonVisibility");

            PointerInput.Move(window, Box(toggle).TranslatePoint(new Point(4, 4), window)!.Value);

            Assert.Equal(1, Icon(toggle).Opacity);
        }

        [AvaloniaFact]
        public void AClick_SwitchesItOn_AndOff()
        {
            var (window, toggle) = Show();

            PointerInput.Click(window, Box(toggle), MouseButton.Left);
            Assert.True(toggle.IsChecked);

            PointerInput.Click(window, Box(toggle), MouseButton.Left);
            Assert.False(toggle.IsChecked);
        }
    }
}
