using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Language;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes;

// The icon toggles look the same: a dim icon while off, the action opacity while on, a lit icon under the pointer.
public class ToggleButtonIconTests
{
    private static (Window window, ToggleButton toggle) Show(string theme = "ToggleButtonIcon")
    {
        var toggle = new ToggleButton { Theme = Tokens.Theme(theme) };
        return (TestWindow.Show(toggle, 200, 100), toggle);
    }

    private static Border Box(Control toggle) => toggle.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "border");

    private static AppIcon Icon(Control toggle) => toggle.GetVisualDescendants().OfType<AppIcon>().Single(icon => icon.IsVisible);

    [AvaloniaTheory]
    [InlineData("ToggleButtonVisibility", "Visible")]
    [InlineData("ToggleButtonPin", "Pin")]
    public void ToolTip_ChangeOfLanguage_FollowsAtOnce(string theme, string english)
    {
        var (_, toggle) = Show(theme);
        Assert.Equal(english, ToolTip.GetTip(toggle));

        UiText.SetTable(Application.Current!, new TextTable([KeyValuePair.Create(english, "translated")]));
        try
        {
            Assert.Equal("translated", ToolTip.GetTip(toggle));
        }
        finally
        {
            UiText.SetTable(Application.Current!, TextTable.English);
        }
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

    [AvaloniaFact]
    public void Show_AnIconToggleThatIsOff_DimsTheIcon()
    {
        var (_, toggle) = Show();

        Assert.Equal(Tokens.Get<double>("OpacityIconIdle"), Icon(toggle).Opacity);
        Assert.Equal(Tokens.Color("ForegroundBrush"), ((ISolidColorBrush)Icon(toggle).Foreground!).Color);
    }

    [AvaloniaFact]
    public void WhileOn_TheIconRestsAtTheActionOpacity_InTheSameColorAsWhileOff()
    {
        var (_, toggle) = Show();

        toggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(Tokens.Get<double>("OpacityIconAction"), Icon(toggle).Opacity);
        Assert.Equal(Tokens.Color("ForegroundBrush"), ((ISolidColorBrush)Icon(toggle).Foreground!).Color);
    }

    [AvaloniaFact]
    public void Eye_VisibleAndHidden_RestsLitAndDim()
    {
        var (_, toggle) = Show("ToggleButtonVisibility");
        Assert.Equal(Tokens.Get<double>("OpacityIconAction"), Icon(toggle).Opacity);

        toggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(Tokens.Get<double>("OpacityIconIdle"), Icon(toggle).Opacity);
    }

    // A value on the template element would beat every style, so a style of the application could not change the opacity,
    // and the on and hover states of the theme would not show either.
    [AvaloniaTheory]
    [InlineData("ToggleButtonIcon")]
    [InlineData("ToggleButtonVisibility")]
    public void TheOpacityOfAnIconToggle_IsAStyle_NotALocalValue(string theme)
    {
        var (_, toggle) = Show(theme);

        toggle.Styles.Add(new Style(x => x.OfType<ToggleButton>().Class(":unchecked").Template().OfType<AppIcon>().Name("icon"))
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
    public void Hover_AHiddenEye_LightsTheIconAndKeepsTheClosedEye()
    {
        var (window, toggle) = Show("ToggleButtonVisibility");
        toggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        PointerInput.Move(window, Box(toggle).TranslatePoint(new Point(4, 4), window)!.Value);

        Assert.Equal(1, Icon(toggle).Opacity);
        Assert.Equal("NotVisible", Icon(toggle).IconKey);
    }

    [AvaloniaTheory]
    [InlineData("ToggleButtonIconBoxed", "Swap")]
    [InlineData("ToggleButtonPause", "Pause")]
    public void Show_AnIconToggleOfAJoinedRow_HasTheBoxOfAToggleAndTheIconOfAButton(string theme, string key)
    {
        var (window, toggle) = Show(theme);
        if (toggle.Content is null)
        {
            toggle.Content = new AppIcon { IconKey = key };
            Dispatcher.UIThread.RunJobs();
        }
        Assert.Equal(key, Icon(toggle).IconKey);
        Assert.Equal(Tokens.Color("SurfaceRaisedBrush"), ((ISolidColorBrush)Box(toggle).Background!).Color);
        var presenter = toggle.GetVisualDescendants().OfType<ContentPresenter>().First(p => p.TemplatedParent == toggle);
        Assert.Equal(Tokens.Get<double>("OpacityIconAction"), presenter.Opacity);

        PointerInput.Move(window, Box(toggle).TranslatePoint(new Point(4, 4), window)!.Value);
        Assert.Equal(1, presenter.Opacity);

        toggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(Tokens.Color("SurfaceOnBrush"), ((ISolidColorBrush)Box(toggle).Background!).Color);
    }

    [AvaloniaFact]
    public void Solo_OffAndOn_IsADimLetterThenADarkLetterOnTheSoloFill()
    {
        var (_, toggle) = Show("ToggleButtonSolo");
        var glyph = toggle.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Name == "glyph");
        Assert.Equal("S", glyph.Text);
        Assert.Equal(Tokens.Get<double>("OpacityIconIdle"), glyph.Opacity);
        Assert.Equal(Colors.Transparent, ((ISolidColorBrush)Box(toggle).Background!).Color);

        toggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(Tokens.Get<Color>("StatusWarning"), ((ISolidColorBrush)Box(toggle).Background!).Color);
        Assert.Equal(Tokens.Color("SoloOnBrush"), ((ISolidColorBrush)Box(toggle).Background!).Color);
        Assert.Equal(Tokens.Color("SurfaceWindowBrush"), ((ISolidColorBrush)glyph.Foreground!).Color);
        Assert.Equal(1, glyph.Opacity);
    }

    [AvaloniaFact]
    public void Solo_InAnEntryWithAColor_TakesTheColorOfTheEntryWhileOff()
    {
        var (_, toggle) = Show("ToggleButtonSolo");
        toggle.Foreground = new SolidColorBrush(Colors.Red);
        Dispatcher.UIThread.RunJobs();

        var glyph = toggle.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Name == "glyph");
        Assert.Equal(Colors.Red, ((ISolidColorBrush)glyph.Foreground!).Color);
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
