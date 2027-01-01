// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Dialogs;
using CMiX.Studio.Avalonia.Views.Shell.Projects;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Positioning;
using Xunit;
using Xunit.Abstractions;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Projects;

public class PanelStartPictureTests(ITestOutputHelper output) : IDisposable
{
    private const string First = @"Y:\Shows\first.cmix";
    private const string Second = @"Y:\Shows\second.cmix";

    private StartPageScreen? screen;

    public void Dispose() => screen?.Dispose();

    private async Task<StartPageScreen> Show(byte[]? picture, params string[] paths)
    {
        screen = new StartPageScreen(picture, paths);
        await screen.ShowAsync();
        return screen;
    }

    private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;
    private static Color Token(string key) => ColorOf((IBrush)Application.Current!.FindResource(key)!);

    private static List<string> ShownTextsOf(StartPageScreen shown) =>
        shown.Part<PanelStartPicture>("startPicture").GetVisualDescendants().OfType<TextBlock>()
            .Where(text => text.IsEffectivelyVisible && !string.IsNullOrEmpty(text.Text)).Select(text => text.Text!).ToList();

    [AvaloniaFact]
    public async Task Show_NothingRecent_SaysWelcomeWithNoOpenAndNoBack()
    {
        var shown = await Show(null);

        Assert.Equal(["CMiX", "Welcome", "Make your first project", "New", "Open File...", "Recover Last Session"], ShownTextsOf(shown));
        Assert.Equal(DialogAbout.VersionOf(typeof(DialogAbout).Assembly), shown.Part<TextOutlined>("versionText").Text);
        Assert.False(shown.Part<Border>("recent").IsVisible);
    }

    [AvaloniaFact]
    public async Task Show_ACard_HasItsNameItsDateAndItsFolder()
    {
        var shown = await Show(null, First);

        Assert.Equal(["first", "28 December 2020", @"Y:\Shows", "Open", "New", "Open File...", "Recover Last Session"], ShownTextsOf(shown)[1..]);
        Assert.Equal(28, StartPageScreen.PartIn<TextBlockTrimmed>(shown.Part<PanelStartPicture>("startPicture"), "nameText").FontSize);
    }

    [AvaloniaFact]
    public async Task ProjectPath_OfTheCard_ShowsBackAndHidesOpen()
    {
        var shown = await Show(null, First, Second);

        shown.ProjectFile.ProjectPath = Second;
        shown.Window.Settle();

        Assert.Equal(["Back to second", "second"], ShownTextsOf(shown)[1..3]);
        Assert.False(shown.Part<Button>("openButton").IsVisible);

        shown.Page.PointedCard = shown.Page.Projects.Cards.Single(card => card.Path == First);
        shown.Window.Settle();
        Assert.True(shown.Part<Button>("openButton").IsVisible);
        Assert.Equal("Back to second", shown.Part<Button>("backButton").Content);
    }

    [AvaloniaFact]
    public async Task Buttons_EachOne_HasItsCommand()
    {
        var shown = await Show(null, First);
        var page = shown.Page;

        Assert.Same(page.OpenCardCommand, shown.Part<Button>("openButton").Command);
        Assert.Same(page.Card, shown.Part<Button>("openButton").CommandParameter);
        Assert.Same(page.ToggleCommand, shown.Part<Button>("backButton").Command);
        Assert.Same(page.Opener.NewProjectCommand, shown.Part<Button>("newButton").Command);
        Assert.Same(page.Opener.OpenProjectCommand, shown.Part<Button>("openFileButton").Command);
        Assert.Same(page.Opener.RecoverLastSessionCommand, shown.Part<Button>("recoverButton").Command);
        Assert.Same(page.OpenCardCommand, shown.Cards[0].Command);
        Assert.Same(page.Projects.Cards[0], shown.Cards[0].CommandParameter);
    }

    [AvaloniaFact]
    public async Task OpenButton_AtRestUnderThePointerAndPressed_HasTheAccent()
    {
        var shown = await Show(null, First);
        var button = shown.Part<Button>("openButton");
        var border = StartPageScreen.PartIn<BorderPositioned>(button, "border");
        Assert.Equal(Token("AccentBrush"), ColorOf(border.Background));
        Assert.Equal(Token("SurfaceRaisedBrush"), ColorOf(StartPageScreen.PartIn<BorderPositioned>(shown.Part<Button>("newButton"), "border").Background));

        var center = shown.BoxOf(button).Center;
        shown.Window.MouseMove(center);
        shown.Window.Settle();
        Assert.Equal(Token("AccentHoverBrush"), ColorOf(border.Background));

        shown.Window.MouseDown(center, MouseButton.Left);
        shown.Window.Settle();
        Assert.Equal(Token("AccentPressedBrush"), ColorOf(border.Background));
    }

    // The worst pixel under each text: the text is hidden, so the frame holds only the picture and the fade.
    [AvaloniaTheory]
    [InlineData(560, 460)]
    [InlineData(1920, 460)]
    [InlineData(908, 940)]
    [InlineData(1920, 1000)]
    public async Task Fade_OverAWhitePicture_KeepsTheTextReadable(double width, double height)
    {
        var shown = await ShowALongNameOverWhite(width, height);
        var texts = new[] { "nameText", "detailText", "folderText", "brandText" }
            .Select(name => StartPageScreen.PartIn<TextBlock>(shown.Part<PanelStartPicture>("startPicture"), name)).ToList();
        foreach (var text in texts)
            text.Opacity = 0;
        shown.Window.Settle();
        var frame = InkFrame.Capture(shown.Window);

        foreach (var text in texts)
            AssertReadable($"{width} x {height}, {text.Name}", ColorOf(text.Foreground), LightestIn(frame, shown.BoxOf(text)));
    }

    // The worst pixel in and next to the letters, when the letters have the color of their outline.
    [AvaloniaTheory]
    [InlineData(560, 460)]
    [InlineData(908, 940)]
    [InlineData(1920, 1000)]
    public async Task VersionText_OverAWhitePicture_IsReadableOnItsOutline(double width, double height)
    {
        var shown = await ShowALongNameOverWhite(width, height);
        var version = shown.Part<TextOutlined>("versionText");
        var (foreground, outline) = (version.Foreground, version.OutlineBrush);
        version.Foreground = outline;
        shown.Window.Settle();
        var behind = InkFrame.Capture(shown.Window);
        version.Foreground = Brushes.Lime;
        version.OutlineBrush = null;
        shown.Window.Settle();
        var letters = InkFrame.Capture(shown.Window);

        var box = shown.BoxOf(version);
        var lightest = PixelsIn(box).Where(pixel => letters.Channel(pixel.X, pixel.Y, 1) - letters.Channel(pixel.X, pixel.Y, 2) > 128)
            .Select(pixel => LightestIn(behind, new Rect(pixel.X - 1, pixel.Y - 1, 3, 3))).MaxBy(LightOf);
        AssertReadable($"{width} x {height}, {version.Name}", ColorOf(foreground), lightest);
    }

    [AvaloniaFact]
    public async Task Show_ALongNameInASmallWindow_CutsTheName()
    {
        var shown = await ShowALongNameOverWhite(560, 460);
        var name = StartPageScreen.PartIn<TextBlockTrimmed>(shown.Part<PanelStartPicture>("startPicture"), "nameText");

        Assert.True(name.TextLayout.TextLines.Single().HasCollapsed);
        Assert.Equal(name.Text, ToolTip.GetTip(name));
    }

    private async Task<StartPageScreen> ShowALongNameOverWhite(double width, double height)
    {
        var shown = await Show(StartPageScreen.Png(Brushes.White), @"Y:\Shows\Dataland\" + new string('m', 60) + ".cmix");
        shown.Window.Width = width;
        shown.Window.Height = height;
        await shown.UntilAsync(() => shown.Part<PanelStartPicture>("startPicture").GetVisualDescendants().OfType<ImagePng>().Single().Source is not null);
        return shown;
    }

    private void AssertReadable(string place, Color text, Color behind)
    {
        var contrast = Contrast(text, behind);
        output.WriteLine($"{place}: {contrast:0.0}");
        Assert.True(contrast >= 4.5, $"{place}: {contrast:0.0}");
    }

    private static IEnumerable<PixelPoint> PixelsIn(Rect box) =>
        from y in Enumerable.Range((int)box.Top, (int)box.Bottom - (int)box.Top)
        from x in Enumerable.Range((int)box.Left, (int)box.Right - (int)box.Left)
        select new PixelPoint(x, y);

    private static Color ColorAt(InkFrame frame, PixelPoint pixel) =>
        Color.FromRgb((byte)frame.Channel(pixel.X, pixel.Y, 2), (byte)frame.Channel(pixel.X, pixel.Y, 1), (byte)frame.Channel(pixel.X, pixel.Y, 0));

    private static Color LightestIn(InkFrame frame, Rect box) => PixelsIn(box).Select(pixel => ColorAt(frame, pixel)).MaxBy(LightOf);

    private static double Contrast(Color text, Color behind) => (LightOf(text) + 0.05) / (LightOf(behind) + 0.05);

    // The relative luminance of WCAG.
    private static double LightOf(Color color) => 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);

    private static double Linear(byte channel)
    {
        var value = channel / 255.0;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
