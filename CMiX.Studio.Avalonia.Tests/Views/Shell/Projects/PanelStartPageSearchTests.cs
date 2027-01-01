// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Projects;
using CMiX.UI.Search;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Projects;

// The search field at the right end of the head, and its keys.
public class PanelStartPageSearchTests : IDisposable
{
    private const string First = @"Y:\first.cmix";
    private const string Second = @"Y:\second.cmix";
    private const string Folder = @"Y:\Shows";

    private StartPageScreen? screen;

    public void Dispose() => screen?.Dispose();

    [AvaloniaTheory]
    [InlineData(460)]
    [InlineData(1000)]
    public async Task SearchField_AtTheRightEnd_CoversNoOtherPart(double width)
    {
        var shown = await Show(340);
        shown.Window.Width = width;
        shown.Window.Settle();
        await shown.UntilAsync(() => shown.Page.Projects.Choice.Total == 340);

        var source = shown.BoxOf(shown.Part<ListBox>("sourceList"));
        var count = shown.BoxOf(shown.Part<TextBlock>("countText"));
        var search = shown.BoxOf(FieldOf(shown));
        Assert.Equal(width - 8, search.Right, 0.5);
        Assert.Equal(160, search.Width, 0.5);
        Assert.Equal((source.Top, source.Height), (search.Top, search.Height));
        Assert.Equal(8, count.Left - source.Right, 0.5);
        Assert.True(count.Right + 8 <= search.Left + 0.5);
        Assert.True(shown.Part<TextBlock>("countText").DesiredSize.Width <= count.Width + 0.5);
    }

    [AvaloniaFact]
    public async Task SearchField_Empty_ShowsTheHintOfTheOtherFields()
    {
        var shown = await Show(0, First);

        LanguageScope.ChangeTwoTimes(
            () => Assert.Equal("搜索", InputOf(shown).Watermark),
            () => Assert.Equal("Search", InputOf(shown).Watermark));
    }

    [AvaloniaFact]
    public async Task Type_WordsWhileCardsComeAndGo_KeepsTheFocusInTheField()
    {
        var shown = await Show(0, First, Second);
        shown.ProjectFile.ProjectPath = First;
        shown.Window.Settle();
        Assert.True(shown.Cards[0].IsFocused);
        FieldOf(shown).FocusInput();

        Type(shown, "sec");
        Assert.Equal(Second, PathOf(Assert.Single(shown.Cards)));
        Assert.True(InputOf(shown).IsFocused);

        Type(shown, "zzz");
        Assert.Empty(shown.Cards);
        Assert.Equal("No match", shown.Part<TextBlock>("emptyText").Text);
        Assert.True(shown.Part<TextBlock>("emptyText").IsVisible);
        Assert.True(FieldOf(shown).IsEffectivelyVisible);
        Assert.Equal("first", StartPageScreen.PartIn<TextBlock>(shown.Part<PanelStartPicture>("startPicture"), "nameText").Text);

        shown.Window.Press(PhysicalKey.Escape);
        await shown.UntilAsync(() => shown.Cards.Count == 2);
        Assert.Equal("", InputOf(shown).Text);
        Assert.True(InputOf(shown).IsFocused);
        Assert.False(shown.Part<TextBlock>("emptyText").IsVisible);
    }

    [AvaloniaFact]
    public async Task Press_EnterInTheField_OpensNothing()
    {
        var shown = await Show(0, First, Second);
        FieldOf(shown).FocusInput();
        Type(shown, "second");

        shown.Window.Press(PhysicalKey.Enter);

        Assert.True(shown.Page.IsOpen);
        Assert.Null(shown.Page.Opener.OpeningCard);
        Assert.Null(shown.ProjectFile.ProjectPath);
        Assert.True(InputOf(shown).IsFocused);
    }

    [AvaloniaFact]
    public async Task Press_TabInTheField_GoesToTheFirstCardThatIsFound()
    {
        var shown = await Show(0, First, Second);
        FieldOf(shown).FocusInput();
        Type(shown, "second");

        shown.Window.Press(PhysicalKey.Tab);

        Assert.True(shown.Cards[0].IsFocused);
        Assert.Equal(Second, PathOf(shown.Cards[0]));
    }

    [AvaloniaFact]
    public async Task Click_TheClearButton_EmptiesTheFieldAndKeepsTheFocus()
    {
        var shown = await Show(0, First, Second);
        FieldOf(shown).FocusInput();
        Type(shown, "second");

        shown.Window.Click(FieldOf(shown).ClearButton!);
        shown.Window.Settle();

        Assert.Equal("", shown.Page.Projects.Choice.SearchText);
        Assert.Equal(2, shown.Cards.Count);
        Assert.True(InputOf(shown).IsFocused);
    }

    private async Task<StartPageScreen> Show(int count, params string[] recentPaths)
    {
        var folder = count == 0 ? "" : Folder;
        screen = new StartPageScreen(null, folder, _ => Found(count), recentPaths);
        await screen.ShowAsync();
        return screen;
    }

    private static IReadOnlyList<FoundProject> Found(int count) =>
        [.. Enumerable.Range(1, count).Select(index => new FoundProject($@"{Folder}\show{index}.cmix", StartPageScreen.SavedAt))];

    private static TextBoxSearch FieldOf(StartPageScreen shown) => shown.Part<TextBoxSearch>("searchField");

    private static TextBox InputOf(StartPageScreen shown) => FieldOf(shown).GetVisualDescendants().OfType<TextBox>().Single();

    private static string? PathOf(CardProject card) => (card.DataContext as ProjectCard)?.Path;

    private static void Type(StartPageScreen shown, string text)
    {
        foreach (var letter in text)
        {
            shown.Window.KeyTextInput(letter.ToString());
            shown.Window.Settle();
        }
    }
}
