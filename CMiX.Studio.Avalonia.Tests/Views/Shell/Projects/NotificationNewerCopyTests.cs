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
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Projects;
using CMiX.UI.Controls.Texts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Projects;

public class NotificationNewerCopyTests : IDisposable
{
    private StartPageScreen? screen;

    public void Dispose()
    {
        screen?.Provider.GetRequiredService<TempFolder>().Dispose();
        screen?.Dispose();
    }

    private async Task<StartPageScreen> Show(double width = 1000, double height = 800, string path = @"Y:\first.cmix")
    {
        screen = new StartPageScreen(null, path);
        screen.Window.Width = width;
        screen.Window.Height = height;
        await screen.ShowAsync();
        screen.Window.Settle();
        return screen;
    }

    private static async Task ShowTheBox(StartPageScreen shown, string name = "Dataland_Night", DateTime? savedAt = null)
    {
        var path = shown.Provider.GetRequiredService<TempFolder>().File(Path.Combine(AutoSaveFolder.TempFolderName, name + "_autosave.cmix"));
        File.SetLastWriteTime(path, savedAt ?? DateTime.Today.AddHours(14).AddMinutes(32));
        await shown.Provider.GetRequiredService<NewerCopy>().ReadAsync();
        shown.Window.Settle();
    }

    private static NotificationNewerCopy BoxIn(StartPageScreen shown) => shown.Part<NotificationNewerCopy>("newerCopy");

    private static List<string> TextsOf(StartPageScreen shown) =>
        BoxIn(shown).GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).OrderBy(text => shown.BoxOf(text).X).Select(text => text.Text!).ToList();

    [AvaloniaFact]
    public async Task Show_ANewerCopyThenAnotherProject_ShowsTheBoxThenHidesIt()
    {
        var shown = await Show();
        Assert.False(BoxIn(shown).IsVisible);

        await ShowTheBox(shown);
        Assert.True(BoxIn(shown).IsEffectivelyVisible);
        Assert.Equal(["Newer copy", "Dataland_Night,", "Today, 14:32", "Recover"], TextsOf(shown));

        shown.ProjectFile.ClearProject();
        shown.Window.Settle();
        Assert.False(BoxIn(shown).IsVisible);
    }

    [AvaloniaFact]
    public async Task Show_ACopyOfAnotherDay_ShowsTheDayAndTheTime()
    {
        var shown = await Show();

        await ShowTheBox(shown, savedAt: new DateTime(2020, 12, 28, 14, 20, 0));

        Assert.Equal(["Newer copy", "Dataland_Night,", "2020-12-28 14:20", "Recover"], TextsOf(shown));
    }

    [AvaloniaTheory]
    [InlineData("Dataland_Night", "timeTodayText", true)]
    [InlineData("28624", "timeTodayText", false)]
    [InlineData("28624", "dayAndTimeText", false)]
    public async Task Show_WithAndWithoutAName_LeavesNoGapBeforeTheTime(string name, string timeText, bool hasName)
    {
        var shown = await Show();

        await ShowTheBox(shown, name, timeText == "dayAndTimeText" ? new DateTime(2020, 12, 28, 14, 20, 0) : null);

        var title = BoxIn(shown).GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "Newer copy");
        var nameText = StartPageScreen.PartIn<TextBlock>(BoxIn(shown), "copyNameText");
        var time = StartPageScreen.PartIn<TextBlock>(BoxIn(shown), timeText);
        Assert.Equal(hasName, nameText.IsVisible);
        Assert.Equal(hasName ? 4 : 3, TextsOf(shown).Count);
        Assert.Equal(8, shown.BoxOf(hasName ? nameText : time).Left - shown.BoxOf(title).Right, 0.5);
    }

    [AvaloniaFact]
    public async Task Show_InChineseAndBack_TranslatesTheBox()
    {
        var shown = await Show();
        await ShowTheBox(shown);

        LanguageScope.ChangeTwoTimes(
            () => Assert.Equal(["较新的副本", "Dataland_Night,", "今天 14:32", "恢复"], TextsOf(shown)),
            () => Assert.Equal(["Newer copy", "Dataland_Night,", "Today, 14:32", "Recover"], TextsOf(shown)));
    }

    [AvaloniaFact]
    public async Task RecoverButton_AClick_RunsTheCommandWithTheCopy()
    {
        var shown = await Show();
        await ShowTheBox(shown);
        var button = StartPageScreen.PartIn<Button>(BoxIn(shown), "recoverCopyButton");
        Assert.Same(shown.Page.Opener.RecoverCopyCommand, button.Command);
        Assert.Same(shown.Page.NewerCopy.Copy, button.CommandParameter);
        Assert.Contains("main", button.Classes);
        shown.Provider.GetRequiredService<UnsavedChanges>().MarkUnsaved();

        var center = shown.BoxOf(button).Center;
        shown.Window.MouseDown(center, MouseButton.Left);
        shown.Window.MouseUp(center, MouseButton.Left);

        Assert.Equal(1, shown.Provider.GetRequiredService<FakeUnsavedChangesPrompt>().TimesAsked);
        Assert.True(BoxIn(shown).IsVisible);
    }

    [AvaloniaTheory]
    [InlineData(1920, 1000, 360)]
    [InlineData(560, 460, 360)]
    [InlineData(300, 460, 276)]
    public async Task Show_TheBox_IsAtTheTopRightAndNeverWiderThanItsRoom(double width, double height, double boxWidth)
    {
        var shown = await Show(width, height);

        await ShowTheBox(shown);

        var box = shown.BoxOf(BoxIn(shown));
        Assert.Equal(width - 8, box.Right, 0.5);
        Assert.Equal(8, box.Top, 0.5);
        Assert.Equal(boxWidth, box.Width, 0.5);
    }

    [AvaloniaFact]
    public async Task Show_ALongName_CutsTheNameAndKeepsTheTimeAndTheButton()
    {
        var shown = await Show(560, 460);

        await ShowTheBox(shown, new string('m', 60), DateTime.Today.AddDays(-1).AddHours(14));

        var name = StartPageScreen.PartIn<TextBlockTrimmed>(BoxIn(shown), "copyNameText");
        var time = StartPageScreen.PartIn<TextBlock>(BoxIn(shown), "dayAndTimeText");
        var button = StartPageScreen.PartIn<Button>(BoxIn(shown), "recoverCopyButton");
        Assert.True(name.TextLayout.TextLines.Single().HasCollapsed);
        Assert.False(time.TextLayout.TextLines.Single().HasCollapsed);
        Assert.True(shown.BoxOf(time).Right <= shown.BoxOf(button).Left);
        Assert.True(shown.BoxOf(name).Width > 40);
        Assert.Equal(360, shown.BoxOf(BoxIn(shown)).Width, 0.5);
    }

    [AvaloniaTheory]
    [InlineData(560, 460)]
    [InlineData(560, 300)]
    [InlineData(1000, 800)]
    public async Task Show_TheBox_CoversNoOtherPartAndMovesNothing(double width, double height)
    {
        var shown = await Show(width, height);
        // A project with a path and a long name shows the button Back, which is the nearest part.
        shown.ProjectFile.ProjectPath = @"Y:\Shows\" + new string('m', 60) + ".cmix";
        shown.Window.Settle();
        var before = PartsOf(shown);

        await ShowTheBox(shown);

        var after = PartsOf(shown);
        Assert.Equal(before.Where(part => part.Name != "backButton"), after.Where(part => part.Name != "backButton"));
        var box = shown.BoxOf(BoxIn(shown));
        Assert.All(after.Where(part => part.Name is not ("startPicture" or "cardList")), part => Assert.False(part.Box.Intersects(box), part.Name));
    }

    private sealed record Part(string Name, Rect Box);

    private static List<Part> PartsOf(StartPageScreen shown) =>
        new[] { "startPicture", "brandText", "versionText", "backButton", "nameText", "newButton", "openFileButton", "recoverButton", "cardList" }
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
            await ShowTheBox(shown);
            shown.ProjectFile.ClearProject();
            shown.Window.Settle();
        }
        finally
        {
            Logger.Sink = originalSink;
        }

        Assert.Empty(sink.Entries.Where(entry => entry.Area == LogArea.Binding && entry.Level >= LogEventLevel.Warning).Select(entry => entry.FlattenedText));
    }
}
