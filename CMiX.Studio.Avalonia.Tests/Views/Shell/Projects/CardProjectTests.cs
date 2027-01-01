// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Projects;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Positioning;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Projects;

public class CardProjectTests : IDisposable
{
    private const string First = @"Y:\first.cmix";
    private const string Second = @"Y:\second.cmix";
    private const string Gone = @"X:\gone.cmix";
    private const string SavedText = "28 December 2020";

    private StartPageScreen? screen;

    public void Dispose() => screen?.Dispose();

    private async Task<StartPageScreen> Show(byte[]? picture, params string[] paths)
    {
        screen = new StartPageScreen(picture, paths);
        await screen.ShowAsync();
        return screen;
    }

    private static string? DetailOf(CardProject card) => StartPageScreen.PartIn<TextBlockShadowed>(card, "detailText").Text;
    private static AppIcon IconOf(CardProject card) => StartPageScreen.PartIn<AppIcon>(card, "pictureIcon");
    private static BorderPositioned BorderOf(CardProject card) => StartPageScreen.PartIn<BorderPositioned>(card, "border");
    private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;
    private static Color Token(string key) => ColorOf((IBrush)Application.Current!.FindResource(key)!);

    private static void Point(StartPageScreen shown, CardProject card)
    {
        shown.Window.MouseMove(shown.BoxOf(card).Center);
        shown.Window.Settle();
    }

    private static void Click(StartPageScreen shown, CardProject card)
    {
        var center = shown.BoxOf(card).Center;
        shown.Window.MouseMove(center);
        shown.Window.MouseDown(center, MouseButton.Left);
        shown.Window.MouseUp(center, MouseButton.Left);
        shown.Window.Settle();
    }

    [AvaloniaFact]
    public async Task Show_ACard_HasItsNameItsDateAndItsPath()
    {
        var card = (await Show(null, First)).Cards.Single();

        Assert.Equal("first", StartPageScreen.PartIn<TextBlockTrimmed>(card, "nameText").Text);
        Assert.Equal(SavedText, DetailOf(card));
        Assert.Equal(First, ToolTip.GetTip(card));
        Assert.True(IconOf(card).IsVisible);
        Assert.Equal("Composition", IconOf(card).IconKey);
    }

    [AvaloniaFact]
    public async Task Show_AFileThatIsGone_IsDimAndAClickDoesNothing()
    {
        var shown = await Show(null, Gone, First);
        var (gone, first) = (shown.Cards[0], shown.Cards[1]);

        Assert.Equal("File not found", DetailOf(gone));
        Assert.Equal("Warning", IconOf(gone).IconKey);
        Assert.Equal(0.5, StartPageScreen.PartIn<DockPanel>(gone, "content").Opacity);
        Assert.Equal(1, StartPageScreen.PartIn<TextBlockShadowed>(gone, "detailText").Opacity);
        Assert.Equal(1, StartPageScreen.PartIn<DockPanel>(first, "content").Opacity);
        Assert.False(gone.IsEffectivelyEnabled);
        Assert.False(gone.Focus());

        Click(shown, gone);
        Assert.True(shown.Page.IsOpen);
        Assert.Null(shown.Page.PointedCard);
    }

    [AvaloniaFact]
    public async Task Click_TheCardOfTheOpenProjectWhoseFileIsGone_ClosesThePage()
    {
        var shown = await Show(null, First, Gone);
        shown.ProjectFile.ProjectPath = Gone;
        shown.Window.Settle();
        var gone = shown.Cards.Single(card => DetailOf(card) == "File not found");
        Assert.True(gone.IsEffectivelyEnabled);

        Click(shown, gone);

        Assert.False(shown.Page.IsOpen);
    }

    [AvaloniaFact]
    public async Task Click_ACard_ShowsOpeningUntilTheEnd()
    {
        var shown = await Show(null, First, Second);
        shown.Provider.GetRequiredService<CMiX.Core.Compositing.Project>().CompositionManager.Edits.AddItem(typeof(CMiX.Core.Compositing.Composition));
        var prompt = shown.Provider.GetRequiredService<FakeUnsavedChangesPrompt>();
        prompt.HeldAnswer = new TaskCompletionSource<UnsavedChangesChoice>();

        Click(shown, shown.Cards[0]);
        Assert.Same(shown.Page.Projects.Cards[0], shown.Page.Opener.OpeningCard);
        Assert.Equal(["Opening...", SavedText], shown.Cards.Select(DetailOf));

        Click(shown, shown.Cards[1]);
        Assert.Equal(1, prompt.TimesAsked);
        Assert.Equal(["Opening...", SavedText], shown.Cards.Select(DetailOf));

        prompt.HeldAnswer.SetResult(UnsavedChangesChoice.Cancel);
        await shown.UntilAsync(() => shown.Page.Opener.OpeningCard is null);
        Assert.Equal([SavedText, SavedText], shown.Cards.Select(DetailOf));
    }

    [AvaloniaFact]
    public async Task PointerEntered_ACard_IsThePointedCardWithTheLookOfTheMockup()
    {
        var shown = await Show(null, First, Second);
        var second = shown.Cards[1];
        Assert.Equal(Token("SurfaceCardBrush"), ColorOf(BorderOf(second).Background));

        Point(shown, second);

        Assert.Same(shown.Page.Projects.Cards[1], shown.Page.PointedCard);
        Assert.Equal(Token("SurfaceRaisedHoverBrush"), ColorOf(BorderOf(second).Background));
        Assert.Equal(Token("OutlineActiveBrush"), ColorOf(BorderOf(second).BorderBrush));

        shown.Window.MouseMove(new Point(1, 1));
        shown.Window.Settle();
        Assert.Same(shown.Page.Projects.Cards[1], shown.Page.PointedCard);
        Assert.Equal(Token("SurfaceCardBrush"), ColorOf(BorderOf(second).Background));
    }

    [AvaloniaFact]
    public async Task Focus_ACard_IsThePointedCardWithTheLookOfTheMockup()
    {
        var shown = await Show(null, First, Second);

        Assert.True(shown.Cards[1].Focus());
        shown.Window.Settle();

        Assert.Same(shown.Page.Projects.Cards[1], shown.Page.PointedCard);
        Assert.Equal(Token("OutlineActiveBrush"), ColorOf(BorderOf(shown.Cards[1]).BorderBrush));
        Assert.Equal(Token("SurfaceCardBrush"), ColorOf(BorderOf(shown.Cards[0]).Background));
    }

    [AvaloniaFact]
    public async Task Show_APicture_Is16To9AndLeavesTheRoundCorner()
    {
        var shown = await Show(StartPageScreen.Png(Brushes.Red), First);
        var card = shown.Cards.Single();
        var picture = StartPageScreen.PartIn<ImagePng>(card, "picture");
        var height = card.Bounds.Height;
        await shown.UntilAsync(() => picture.Source is not null);

        Assert.Equal(height, card.Bounds.Height);
        Assert.Equal(picture.Bounds.Width * 9 / 16, picture.Bounds.Height, 1.0);
        Assert.False(IconOf(card).IsVisible);
        var frame = InkFrame.Capture(shown.Window);
        var box = shown.BoxOf(card);
        var corner = RedAt(frame, box.TopLeft);
        Assert.True(corner < 60, $"The corner has a red of {corner}.");
        Assert.True(RedAt(frame, box.TopLeft + new Point(8, 8)) > 240);
    }

    // Red is the largest channel, in both orders of a frame.
    private static int RedAt(InkFrame frame, Point place) =>
        Math.Max(frame.Channel((int)place.X, (int)place.Y, 0), frame.Channel((int)place.X, (int)place.Y, 2));
}
