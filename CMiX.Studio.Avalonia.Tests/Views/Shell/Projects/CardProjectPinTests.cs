// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Logging;
using Avalonia.Media;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Projects;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Projects;

// The pin in the picture of a card.
public class CardProjectPinTests : IDisposable
{
    private const string First = @"Y:\first.cmix";
    private const string Second = @"Y:\second.cmix";
    private const string Third = @"Y:\third.cmix";

    private static readonly Point Away = new(1, 1);

    private StartPageScreen? screen;

    public void Dispose() => screen?.Dispose();

    private async Task<StartPageScreen> Show(byte[]? picture = null, params string[] pins)
    {
        screen = new StartPageScreen(picture, First, Second, Third);
        foreach (var pin in pins)
            screen.Provider.GetRequiredService<PinnedProjects>().Toggle(pin);
        await screen.ShowAsync();
        return screen;
    }

    private static CardProject CardOf(StartPageScreen shown, string path) => shown.Cards.Single(card => PathOf(card) == path);
    private static string PathOf(Control card) => ((ProjectCard)card.DataContext!).Path;
    private static ToggleButton PinOf(StartPageScreen shown, string path) => StartPageScreen.PartIn<ToggleButton>(CardOf(shown, path), "pinToggle");
    private static bool IsPinShown(StartPageScreen shown, string path) => PinOf(shown, path).IsEffectivelyVisible;
    private static IEnumerable<string> PathsOf(StartPageScreen shown) => shown.Cards.Select(PathOf);

    // The pin shows when the pointer is on the card.
    private static void ClickPin(StartPageScreen shown, string path)
    {
        shown.Window.Hover(CardOf(shown, path));
        shown.Window.Click(PinOf(shown, path));
    }

    private static void FocusPin(StartPageScreen shown, string path)
    {
        CardOf(shown, path).Focus();
        shown.Window.Press(PhysicalKey.Tab);
        Assert.True(PinOf(shown, path).IsFocused);
    }

    [AvaloniaFact]
    public async Task Pin_HoverFocusAndPinned_ShowsOnlyInTheseThreeCases()
    {
        var shown = await Show(null, First);
        shown.Window.Hover(Away);
        Assert.True(CardOf(shown, First).IsFocused);
        Assert.False(IsPinShown(shown, Second));

        shown.Window.Hover(CardOf(shown, Second));
        Assert.True(IsPinShown(shown, Second));
        Assert.False(IsPinShown(shown, Third));

        shown.Window.Hover(Away);
        Assert.False(IsPinShown(shown, Second));
        CardOf(shown, Second).Focus();
        shown.Window.Settle();
        Assert.True(IsPinShown(shown, Second));
        Assert.True(IsPinShown(shown, First));

        shown.Window.Press(PhysicalKey.Tab);
        Assert.True(PinOf(shown, Second).IsFocused);
        Assert.True(IsPinShown(shown, Second));
    }

    [AvaloniaFact]
    public async Task Click_ThePin_MovesTheCardAndOpensNoProject()
    {
        var shown = await Show();
        var picture = shown.Part<PanelStartPicture>("startPicture");
        var before = shown.BoxOf(picture);

        ClickPin(shown, Third);

        Assert.Equal([Third, First, Second], PathsOf(shown));
        Assert.True(PinOf(shown, Third).IsChecked);
        AssertOpenedNothing(shown);
        Assert.True(PinOf(shown, Third).IsFocused);
        Assert.Equal(before, shown.BoxOf(picture));

        ClickPin(shown, Third);

        Assert.Equal([First, Second, Third], PathsOf(shown));
        Assert.False(PinOf(shown, Third).IsChecked);
        AssertOpenedNothing(shown);
    }

    [AvaloniaTheory]
    [InlineData(PhysicalKey.Enter)]
    [InlineData(PhysicalKey.Space)]
    public async Task Press_AKeyOnThePin_TogglesItAndKeepsTheFocusOnIt(PhysicalKey key)
    {
        var shown = await Show();
        FocusPin(shown, Third);

        shown.Window.Press(key);
        Assert.Equal([Third, First, Second], PathsOf(shown));
        Assert.True(PinOf(shown, Third).IsFocused);
        Assert.Equal(Third, shown.Page.PointedCard?.Path);

        shown.Window.Press(key);
        Assert.Equal([First, Second, Third], PathsOf(shown));
        Assert.True(PinOf(shown, Third).IsFocused);
        AssertOpenedNothing(shown);
    }

    // A shortcut took the press, so the pin gets only the release.
    [AvaloniaFact]
    public async Task Release_SpaceWithNoPressOnThePin_ChangesNothing()
    {
        var shown = await Show();
        FocusPin(shown, Third);

        shown.Window.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.Control);
        shown.Window.Settle();

        Assert.Equal([First, Second, Third], PathsOf(shown));
        AssertOpenedNothing(shown);
    }

    [AvaloniaFact]
    public async Task Press_EnterOnThePinOfAProjectOutsideTheList_GivesTheFocusToThePage()
    {
        var shown = await Show(null, @"Y:\other.cmix");
        FocusPin(shown, @"Y:\other.cmix");

        shown.Window.Press(PhysicalKey.Enter);
        Assert.Equal([First, Second, Third], PathsOf(shown));
        Assert.True(shown.View.IsFocused);

        shown.Window.Press(PhysicalKey.Enter);
        AssertOpenedNothing(shown);
    }

    [AvaloniaFact]
    public async Task Update_TheFileOfThePinWithTheFocusIsGone_GivesTheFocusToTheFirstCard()
    {
        var shown = await Show();
        FocusPin(shown, Third);

        shown.Page.Projects.Cards[2].Update(null);
        shown.Page.OpenCardCommand.NotifyCanExecuteChanged();
        shown.Window.Settle();

        Assert.False(PinOf(shown, Third).IsEffectivelyEnabled);
        Assert.True(CardOf(shown, First).IsFocused);
    }

    [AvaloniaFact]
    public async Task ToolTip_OffAndOn_SaysWhatAClickDoes()
    {
        var shown = await Show(null, First);

        LanguageScope.ChangeTwoTimes(
            () => Assert.Equal(["取消固定", "固定"], new[] { First, Second }.Select(path => ToolTip.GetTip(PinOf(shown, path)))),
            () => Assert.Equal(["Unpin", "Pin"], new[] { First, Second }.Select(path => ToolTip.GetTip(PinOf(shown, path)))));
    }

    [AvaloniaFact]
    public async Task Pin_OnAWhitePicture_IsADarkBoxInTheTopRightCorner()
    {
        var shown = await Show(StartPageScreen.Png(Brushes.White), First);
        var card = CardOf(shown, First);
        await shown.UntilAsync(() => StartPageScreen.PartIn<ImagePng>(card, "picture").Source is not null);

        var box = shown.BoxOf(PinOf(shown, First));
        var picture = shown.BoxOf(StartPageScreen.PartIn<ImagePng>(card, "picture"));
        Assert.Equal(new Size(24, 24), box.Size);
        Assert.Equal(8, box.Top - picture.Top, 0.5);
        Assert.Equal(8, picture.Right - box.Right, 0.5);
        var frame = InkFrame.Capture(shown.Window);
        Assert.True(frame.Channel((int)box.Left + 3, (int)box.Center.Y, 1) < 60);
        Assert.True(frame.Channel((int)box.Left - 3, (int)box.Center.Y, 1) > 240);
    }

    [AvaloniaFact]
    public async Task Click_ThePinTwoTimes_LogsNoBindingError()
    {
        var originalSink = Logger.Sink;
        var sink = new RecordingLogSink(null);
        Logger.Sink = sink;
        try
        {
            var shown = await Show();
            ClickPin(shown, Third);
            ClickPin(shown, Third);
        }
        finally
        {
            Logger.Sink = originalSink;
        }

        Assert.Empty(sink.Entries.Where(entry => entry.Area == LogArea.Binding && entry.Level >= LogEventLevel.Warning).Select(entry => entry.FlattenedText));
    }

    private static void AssertOpenedNothing(StartPageScreen shown)
    {
        Assert.True(shown.Page.IsOpen);
        Assert.Null(shown.Page.Opener.OpeningCard);
        Assert.Null(shown.ProjectFile.ProjectPath);
    }
}
