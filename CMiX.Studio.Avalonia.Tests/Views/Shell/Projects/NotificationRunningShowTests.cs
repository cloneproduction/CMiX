// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Logging;
using Avalonia.VisualTree;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Projects;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Projects;

public class NotificationRunningShowTests : IDisposable
{
    private StartPageScreen? screen;
    private SyncPeerPhases? phases;

    public void Dispose()
    {
        phases?.Dispose();
        screen?.Provider.GetRequiredService<TempFolder>().Dispose();
        screen?.Dispose();
    }

    private async Task<StartPageScreen> Show(double width = 1000, double height = 800)
    {
        screen = new StartPageScreen(null, @"Y:\first.cmix");
        phases = new SyncPeerPhases(screen.Provider);
        screen.Window.Width = width;
        screen.Window.Height = height;
        await screen.ShowAsync();
        screen.Window.Settle();
        return screen;
    }

    private void ShowTheBox(StartPageScreen shown, string host = "DL-WALL-01", bool isPrimary = true)
    {
        phases!.Show(SyncPhase.NotInSync);
        phases.Read(SyncPeerPhases.Engine(host, isPrimary));
        shown.Window.Settle();
    }

    private static async Task ShowTheNewerCopy(StartPageScreen shown)
    {
        shown.Provider.GetRequiredService<TempFolder>().File(Path.Combine(ProjectCopies.TempFolderName, "Dataland_Night_autosave.cmix"));
        await shown.Provider.GetRequiredService<NewerCopy>().ReadAsync();
        shown.Window.Settle();
    }

    private static NotificationRunningShow BoxIn(StartPageScreen shown) => shown.Part<NotificationRunningShow>("runningShow");

    private static Button ButtonIn(StartPageScreen shown) => StartPageScreen.PartIn<Button>(BoxIn(shown), "pullButton");

    private static List<string> TextsOf(StartPageScreen shown) =>
        BoxIn(shown).GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).OrderBy(text => shown.BoxOf(text).X).Select(text => text.Text!).ToList();

    [AvaloniaFact]
    public async Task Show_ARunningShowThenTheJoin_ShowsTheBoxThenHidesIt()
    {
        var shown = await Show();
        Assert.False(BoxIn(shown).IsVisible);

        ShowTheBox(shown);
        Assert.True(BoxIn(shown).IsEffectivelyVisible);
        Assert.Equal(["A show is running", "on DL-WALL-01", "Load from engine"], TextsOf(shown));

        phases!.Show(SyncPhase.Connected);
        shown.Window.Settle();
        Assert.False(BoxIn(shown).IsVisible);
    }

    [AvaloniaFact]
    public async Task Show_NoPrimary_HasTheTitleOnly()
    {
        var shown = await Show();

        ShowTheBox(shown, isPrimary: false);

        Assert.Equal(["A show is running", "Load from engine"], TextsOf(shown));
    }

    [AvaloniaFact]
    public async Task Show_InChineseAndBack_TranslatesTheBox()
    {
        var shown = await Show();
        ShowTheBox(shown);

        LanguageScope.ChangeTwoTimes(
            () => Assert.Equal(["演出正在运行", "在 DL-WALL-01 上", "从渲染引擎加载"], TextsOf(shown)),
            () => Assert.Equal(["A show is running", "on DL-WALL-01", "Load from engine"], TextsOf(shown)));
    }

    [AvaloniaFact]
    public async Task PullButton_AClick_RunsTheCommandAndIsOffUntilItEnds()
    {
        var shown = await Show();
        ShowTheBox(shown);
        var button = ButtonIn(shown);
        Assert.Contains("main", button.Classes);
        Assert.True(button.IsEffectivelyEnabled);
        shown.Provider.GetRequiredService<UnsavedChanges>().MarkUnsaved();
        var prompt = shown.Provider.GetRequiredService<FakeUnsavedChangesPrompt>();
        prompt.HeldAnswer = new TaskCompletionSource<UnsavedChangesChoice>();

        var center = shown.BoxOf(button).Center;
        shown.Window.MouseDown(center, MouseButton.Left);
        shown.Window.MouseUp(center, MouseButton.Left);

        Assert.Equal(1, prompt.TimesAsked);
        Assert.False(button.IsEffectivelyEnabled);
        prompt.HeldAnswer.SetResult(UnsavedChangesChoice.Cancel);
        await shown.UntilAsync(() => button.IsEffectivelyEnabled);
        Assert.True(BoxIn(shown).IsVisible);
        Assert.True(shown.Page.IsOpen);
    }

    [AvaloniaTheory]
    [InlineData(1920, 1000, 360)]
    [InlineData(560, 460, 360)]
    [InlineData(300, 460, 276)]
    public async Task Show_TheBox_IsAtTheTopRightAndNeverWiderThanItsRoom(double width, double height, double boxWidth)
    {
        var shown = await Show(width, height);

        ShowTheBox(shown);

        var box = shown.BoxOf(BoxIn(shown));
        Assert.Equal(width - 8, box.Right, 0.5);
        Assert.Equal(8, box.Top, 0.5);
        Assert.Equal(boxWidth, box.Width, 0.5);
    }

    [AvaloniaFact]
    public async Task Show_ALongHost_CutsTheHostAndKeepsTheTitleAndTheButton()
    {
        var shown = await Show(560, 460);

        ShowTheBox(shown, new string('m', 60));

        var host = StartPageScreen.PartIn<TextBlockTrimmed>(BoxIn(shown), "hostText");
        var title = BoxIn(shown).GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "A show is running");
        Assert.True(host.TextLayout.TextLines.Single().HasCollapsed);
        Assert.Equal(host.Text, ToolTip.GetTip(host));
        Assert.False(title.TextLayout.TextLines.Single().HasCollapsed);
        Assert.True(shown.BoxOf(host).Right <= shown.BoxOf(ButtonIn(shown)).Left);
        Assert.True(shown.BoxOf(host).Width > 40);
    }

    [AvaloniaFact]
    public async Task Show_TheTwoBoxes_PutsTheShowAboveTheCopy()
    {
        var shown = await Show();
        await ShowTheNewerCopy(shown);
        var copy = shown.Part<NotificationNewerCopy>("newerCopy");
        Assert.Equal(8, shown.BoxOf(copy).Top, 0.5);

        ShowTheBox(shown);

        Assert.Equal(8, shown.BoxOf(BoxIn(shown)).Top, 0.5);
        Assert.Equal(4, shown.BoxOf(copy).Top - shown.BoxOf(BoxIn(shown)).Bottom, 0.5);
        Assert.Equal(shown.BoxOf(BoxIn(shown)).Left, shown.BoxOf(copy).Left, 0.5);
    }

    [AvaloniaTheory]
    [InlineData(560, 460)]
    [InlineData(560, 300)]
    [InlineData(1000, 800)]
    public async Task Show_TheTwoBoxes_CoverNoOtherPartAndMoveNothing(double width, double height)
    {
        var shown = await Show(width, height);
        // A project with a path and a long name shows the button Back, which is the nearest part.
        shown.ProjectFile.ProjectPath = @"Y:\Shows\" + new string('m', 60) + ".cmix";
        shown.Window.Settle();
        var before = PartsOf(shown);
        var extent = shown.Part<ScrollViewer>("scrollPage").Extent;

        ShowTheBox(shown);
        await ShowTheNewerCopy(shown);

        var after = PartsOf(shown);
        Assert.Equal(extent, shown.Part<ScrollViewer>("scrollPage").Extent);
        Assert.Equal(before.Where(part => part.Name != "backButton"), after.Where(part => part.Name != "backButton"));
        var boxes = shown.BoxOf(shown.Part<StackPanelSections>("notifications"));
        Assert.True(shown.Part<NotificationNewerCopy>("newerCopy").IsEffectivelyVisible);
        Assert.All(after.Where(part => part.Name is not ("startPicture" or "cardList")), part => Assert.False(part.Box.Intersects(boxes), part.Name));

        phases!.Show(SyncPhase.Connected);
        shown.Window.Settle();
        Assert.Equal(extent, shown.Part<ScrollViewer>("scrollPage").Extent);
    }

    private sealed record Part(string Name, Rect Box);

    private static List<Part> PartsOf(StartPageScreen shown) =>
        new[] { "startPicture", "brandText", "versionText", "backButton", "nameText", "detailText", "folderText", "openButton", "newButton", "openFileButton", "recoverButton", "cardList" }
            .Select(name => new Part(name, shown.BoxOf(shown.View.GetVisualDescendants().OfType<Control>().First(control => control.Name == name)))).ToList();

    [AvaloniaFact]
    public async Task Show_WithAndWithoutTheBox_LogsNoBindingError()
    {
        var originalSink = Logger.Sink;
        var sink = new RecordingLogSink(null);
        Logger.Sink = sink;
        try
        {
            var shown = await Show();
            ShowTheBox(shown);
            phases!.Show(SyncPhase.Connected);
            shown.Window.Settle();
        }
        finally
        {
            Logger.Sink = originalSink;
        }

        Assert.Empty(sink.Entries.Where(entry => entry.Area == LogArea.Binding && entry.Level >= LogEventLevel.Warning).Select(entry => entry.FlattenedText));
    }
}
