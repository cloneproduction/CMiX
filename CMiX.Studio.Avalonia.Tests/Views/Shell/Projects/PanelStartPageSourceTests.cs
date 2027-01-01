// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Projects;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Projects;

// The head of the list: Recent or Projects Folder, and the count beside it.
public class PanelStartPageSourceTests : IDisposable
{
    private const string First = @"Y:\first.cmix";
    private const string Folder = @"Y:\Shows";

    private readonly ManualResetEventSlim drive = new(initialState: true);
    private StartPageScreen? screen;

    public void Dispose()
    {
        drive.Set();
        screen?.Dispose();
    }

    [AvaloniaFact]
    public async Task Show_NothingRecentAndNoFolder_SaysWelcomeWithNoHead()
    {
        var shown = await Show("", 0);

        Assert.False(shown.Part<Border>("recent").IsVisible);
        Assert.True(shown.Part<Control>("welcome").IsVisible);
        Assert.True(shown.Part<Button>("newButton").IsFocused);
    }

    [AvaloniaFact]
    public async Task Show_NothingRecentAndAFolder_StartsOnTheFolder()
    {
        var shown = await Show(Folder, 2);
        await shown.UntilAsync(() => shown.Cards.Count == 2);

        Assert.True(shown.Part<Border>("recent").IsVisible);
        Assert.Equal(ProjectSource.Folder, List(shown).SelectedItem);
        Assert.False(shown.Part<Control>("welcome").IsVisible);
    }

    [AvaloniaFact]
    public async Task Show_AFolderThatDoesNotAnswer_ShowsRecentAtOnceAndTheFolderLater()
    {
        drive.Reset();
        var shown = await Show(Folder, 2, First);
        Assert.Equal(ProjectSource.Recent, List(shown).SelectedItem);
        Assert.Single(shown.Cards);

        ClickItem(shown, ProjectSource.Folder);
        Assert.Empty(shown.Cards);
        Assert.False(shown.Part<TextBlock>("emptyText").IsVisible);

        drive.Set();
        await shown.UntilAsync(() => shown.Cards.Count == 2);
        Assert.False(shown.Part<TextBlock>("emptyText").IsVisible);
    }

    [AvaloniaFact]
    public async Task EmptyText_EachEmptyList_ShowsItsText()
    {
        var shown = await Show("", 0, First);
        var text = shown.Part<TextBlock>("emptyText");
        Assert.False(text.IsVisible);

        ClickItem(shown, ProjectSource.Folder);
        Assert.Equal("No projects folder. Choose one in Preferences.", text.Text);
        Assert.True(text.IsVisible);

        shown.Provider.GetRequiredService<StartPageState>().ChooseFolder(Folder);
        await shown.UntilAsync(() => text.Text == "No project in this folder");

        shown.Provider.GetRequiredService<SettingsFile<StartPageSettings>>().Change(settings => settings.RecentProjects.Clear());
        ClickItem(shown, ProjectSource.Recent);
        Assert.Equal("No project was opened on this PC yet", text.Text);
        Assert.Equal(TreeLook.Token("TextMutedBrush"), TreeLook.ColorOf(text.Foreground));
        LanguageScope.ChangeTwoTimes(
            () => Assert.Equal("此电脑上尚未打开过项目", text.Text),
            () => Assert.Equal("No project was opened on this PC yet", text.Text));
    }

    [AvaloniaTheory]
    [InlineData(100, false)]
    [InlineData(340, true)]
    public async Task CountText_OfAFolder_ShowsOnlyAbove100Projects(int count, bool isShown)
    {
        var shown = await Show(Folder, count);
        await shown.UntilAsync(() => shown.Page.Projects.Choice.Total == count);
        var text = shown.Part<TextBlock>("countText");

        Assert.Equal(isShown, text.IsVisible);
        if (!isShown)
            return;

        Assert.Equal($"{ProjectChoice.Shown} of 340", text.Text);
        Assert.Equal(8, shown.BoxOf(text).Left - shown.BoxOf(List(shown)).Right);
        LanguageScope.ChangeTwoTimes(
            () => Assert.Equal("340 中的 100", text.Text),
            () => Assert.Equal("100 of 340", text.Text));
    }

    [AvaloniaFact]
    public async Task SourceList_AtTheLeft_HasTheWidthOfItsTexts()
    {
        var shown = await Show("", 0, First);
        var list = List(shown);

        Assert.Equal(8, shown.BoxOf(list).Left);
        Assert.Equal(24, list.Bounds.Height);
        Assert.InRange(list.Bounds.Width, 100, 300);
        var items = list.GetVisualDescendants().OfType<ListBoxItem>().ToList();
        Assert.Equal(["Recent", "Projects Folder"], items.Select(item => TextOf(item).Text));
        Assert.Equal(shown.BoxOf(items[0]).Right - 1, shown.BoxOf(items[1]).Left);
        Assert.All(items, item => Assert.True(shown.BoxOf(TextOf(item)).Width <= shown.BoxOf(item).Width));
    }

    [AvaloniaFact]
    public async Task Source_ChangedByTheModelAndByAClick_IsTheSameInBoth()
    {
        var shown = await Show("", 0, First);
        var choice = shown.Page.Projects.Choice;

        choice.Source = ProjectSource.Folder;
        shown.Window.Settle();
        Assert.Equal(ProjectSource.Folder, List(shown).SelectedItem);

        ClickItem(shown, ProjectSource.Recent);
        Assert.Equal(ProjectSource.Recent, choice.Source);
    }

    [AvaloniaFact]
    public async Task SourceList_ACtrlClickOnTheSelectedItem_KeepsItSelected()
    {
        var shown = await Show("", 0, First);

        shown.Window.Click(ItemOf(shown, ProjectSource.Recent), modifiers: RawInputModifiers.Control);
        shown.Window.Settle();

        Assert.Equal(ProjectSource.Recent, List(shown).SelectedItem);
        Assert.Equal(ProjectSource.Recent, shown.Page.Projects.Choice.Source);
    }

    [AvaloniaFact]
    public async Task Source_AnEmptyFolder_MovesNothingAboveTheList()
    {
        var shown = await Show(Folder, 0, First);
        var (picture, head) = (shown.Part<PanelStartPicture>("startPicture"), List(shown));
        var before = (shown.BoxOf(picture), shown.BoxOf(head));

        ClickItem(shown, ProjectSource.Folder);
        await shown.UntilAsync(() => shown.Part<TextBlock>("emptyText").IsVisible);

        Assert.Equal(before, (shown.BoxOf(picture), shown.BoxOf(head)));
        Assert.Equal("first", StartPageScreen.PartIn<TextBlock>(picture, "nameText").Text);
        Assert.False(shown.Part<Control>("welcome").IsVisible);
    }

    [AvaloniaFact]
    public async Task Press_TabAndArrows_GoThroughTheHeadAndChangeTheSource()
    {
        var shown = await Show("", 0, First);
        Assert.True(shown.Cards[0].IsFocused);

        var search = shown.Part<TextBox>("PART_Search");
        shown.Window.Press(PhysicalKey.Tab, RawInputModifiers.Shift);
        Assert.True(search.IsFocused);
        shown.Window.Press(PhysicalKey.Tab, RawInputModifiers.Shift);
        Assert.True(ItemOf(shown, ProjectSource.Recent).IsFocused);
        shown.Window.Press(PhysicalKey.Tab);
        Assert.True(search.IsFocused);
        shown.Window.Press(PhysicalKey.Tab);
        Assert.True(shown.Cards[0].IsFocused);

        ItemOf(shown, ProjectSource.Recent).Focus();
        shown.Window.Press(PhysicalKey.ArrowRight);
        Assert.Equal(ProjectSource.Folder, shown.Page.Projects.Choice.Source);
        Assert.True(ItemOf(shown, ProjectSource.Folder).IsFocused);

        shown.Window.Press(PhysicalKey.ArrowLeft);
        Assert.Equal(ProjectSource.Recent, shown.Page.Projects.Choice.Source);
        Assert.True(ItemOf(shown, ProjectSource.Recent).IsFocused);
    }

    [AvaloniaTheory]
    [InlineData(ProjectSource.Recent)]
    [InlineData(ProjectSource.Folder)]
    public async Task ToolTip_OfProjectsFolder_IsItsPathAndFollowsThePreferences(ProjectSource source)
    {
        var shown = await Show("", 0, First);
        ClickItem(shown, source);
        var state = shown.Provider.GetRequiredService<StartPageState>();
        object? Tip() => ToolTip.GetTip(ItemOf(shown, ProjectSource.Folder));
        Assert.Null(Tip());

        state.ChooseFolder(Folder);
        Assert.Equal(Folder, Tip());

        state.ChooseFolder(@"Z:\Archive");
        Assert.Equal(@"Z:\Archive", Tip());
        Assert.Null(ToolTip.GetTip(ItemOf(shown, ProjectSource.Recent)));

        state.ResetProjectsFolderCommand.Execute(null);
        Assert.Null(Tip());
    }

    [AvaloniaFact]
    public async Task ToolTip_AFolderChosenBeforeTheFirstOpen_IsItsPath()
    {
        screen = new StartPageScreen(null, First);
        screen.Window.Show();
        screen.Provider.GetRequiredService<StartPageState>().ChooseFolder(Folder);

        await screen.ShowAsync();
        screen.Window.Settle();

        Assert.Equal(Folder, ToolTip.GetTip(ItemOf(screen, ProjectSource.Folder)));
    }

    private async Task<StartPageScreen> Show(string folder, int count, params string[] recentPaths)
    {
        screen = new StartPageScreen(null, folder, path => ReadWhenTheDriveAnswers(path, count), recentPaths);
        await screen.ShowAsync();
        return screen;
    }

    private IReadOnlyList<FoundProject> ReadWhenTheDriveAnswers(string path, int count)
    {
        drive.Wait();
        if (path == "")
            return [];

        return [.. Enumerable.Range(1, count).Select(index => new FoundProject($@"{path}\show{index}.cmix", StartPageScreen.SavedAt))];
    }

    private static ListBox List(StartPageScreen shown) => shown.Part<ListBox>("sourceList");

    private static ListBoxItem ItemOf(StartPageScreen shown, ProjectSource source) =>
        List(shown).GetVisualDescendants().OfType<ListBoxItem>().Single(item => Equals(item.DataContext, source));

    private static void ClickItem(StartPageScreen shown, ProjectSource source)
    {
        shown.Window.Click(ItemOf(shown, source));
        shown.Window.Settle();
    }

    private static TextBlock TextOf(ListBoxItem item) => item.GetVisualDescendants().OfType<TextBlock>().Single();
}
