// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Logging;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Language;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Networking;

// The line of an engine, in the list of a panel.
public class EntryEngineTests : IDisposable
{
    private const double WidePanel = 1000;
    private const int MostVisuals = 60;

    private static readonly double[] PanelWidths = [340, 352, 372, 380, 441, 450, 530, 701, 710, 1000];

    private readonly TestWindows windows = new();

    public void Dispose()
    {
        UiText.SetTable(Application.Current!, TextTable.English);
        windows.Dispose();
    }

    public static TheoryData<double, string> WidthsAndLanguages()
    {
        var data = new TheoryData<double, string>();
        foreach (var width in PanelWidths)
        {
            foreach (var language in new[] { nameof(LanguageChoice.English), nameof(LanguageChoice.Chinese), nameof(LanguageChoice.Turkish) })
                data.Add(width, language);
        }

        return data;
    }

    private static TextTable TableOf(string language) => language switch
    {
        nameof(LanguageChoice.Chinese) => LanguageChoice.Chinese.Table(),
        nameof(LanguageChoice.Turkish) => LanguageChoice.Turkish.Table(),
        _ => TextTable.English
    };

    private EngineLinesScreen ShowScreen(double panelWidth, params EngineRow[] rows) => new(windows, panelWidth, null, [EngineRows.Running("First"), .. rows]);

    // The line of the engine in the list.
    private EntryEngine Show(EngineRow row) => ShowScreen(WidePanel, row).Entries[1];

    private static T Part<T>(EntryEngine entry, string name) where T : Control =>
        entry.GetVisualDescendants().OfType<T>().Single(part => part.Name == name);

    private static ListBoxItem ContainerOf(EntryEngine entry) => entry.FindAncestorOfType<ListBoxItem>()!;

    private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    private static Color Token(string key) => ColorOf(EngineLinesScreen.Resource<IBrush>(key));

    private static Color DotColor(EntryEngine entry) => ColorOf(Part<Ellipse>(entry, "dot").Fill);

    private static TextBlock TextOf(ProgressBar bar) => bar.GetVisualDescendants().OfType<TextBlock>().Single();

    private static Color ColorOfText(EntryEngine entry, string text) =>
        ColorOf(entry.GetVisualDescendants().OfType<TextBlock>().Single(block => block.IsEffectivelyVisible && block.Text == text).Foreground);

    // The text has its whole width, and it lies inside the place of its part in the line.
    private static void AssertNotCut(EntryEngine entry, TextBlock text)
    {
        var needed = text.TextLayout.WidthIncludingTrailingWhitespace + text.Padding.Left + text.Padding.Right;
        Assert.True(needed <= text.Bounds.Width + 0.01, $"{text.Text} needs {needed} and has {text.Bounds.Width}.");
        Assert.False(text.TextLayout.TextLines[0].HasCollapsed);

        var grid = EngineLinesScreen.GridOf(entry);
        var part = grid.Children.Single(child => child == text || child.IsVisualAncestorOf(text));
        var place = global::Avalonia.Layout.LayoutInformation.GetPreviousArrangeBounds(part)!.Value;
        var box = new Rect(text.Bounds.Size).TransformToAABB(text.TransformToVisual(grid)!.Value);
        Assert.True(box.Left >= place.Left && box.Right <= place.Right, $"{text.Text} at {box} leaves its place {place}.");
    }

    private static void AssertNoTextIsCut(EntryEngine entry, params string[] expected)
    {
        var grid = EngineLinesScreen.GridOf(entry);
        var texts = entry.GetVisualDescendants().OfType<TextBlock>()
            .Where(text => text.IsEffectivelyVisible && text.TranslatePoint(default, grid)!.Value.X < grid.Bounds.Width)
            .ToList();

        Assert.Equal(expected, texts.Select(text => text.Text));
        Assert.All(texts, text => AssertNotCut(entry, text));
    }

    [AvaloniaTheory]
    [MemberData(nameof(WidthsAndLanguages))]
    public void Texts_OfTheLongestValues_AreNotCut(double panelWidth, string language)
    {
        UiText.SetTable(Application.Current!, TableOf(language));
        var running = EngineRows.Running("DL-WALL-01", EngineRows.LongestReport);
        var late = EngineRows.Running("DL-WALL-02", EngineRows.LongestReport);
        EngineRows.ShowLate(late, 120);
        var lost = EngineRows.Running("DL-WALL-03");
        EngineRows.ShowLost(lost, 9999);
        var other = EngineRows.InState(EngineState.OtherVersion);
        var unknown = EngineRows.InState(EngineState.Unknown);

        var frozen = EngineRows.Running("DL-WALL-04");
        EngineRows.ShowFrozen(frozen, 99999);

        var entries = ShowScreen(panelWidth, running, late, lost, other, unknown, frozen).Entries;

        List<string> loads = ["100", string.Format("{0:0.0}", 24.0)];
        if (panelWidth > GridEngine.CpuLimit)
            loads.Add("100");
        if (panelWidth > GridEngine.SlowestFrameLimit)
            loads.Add("4999 ms");
        AssertNoTextIsCut(entries[1], ["DL-WALL-01", .. loads, "120 fps"]);
        AssertNoTextIsCut(entries[2], ["DL-WALL-02", .. loads, UiText.Format("{0} s late", 120)]);
        AssertNoTextIsCut(entries[3], "DL-WALL-03", UiText.Format("Lost {0} s", 9999));
        AssertNoTextIsCut(entries[4], "DL-WALL-01", UiText.Of("Other version"));
        AssertNoTextIsCut(entries[5], "DL-WALL-01", UiText.Of("Unknown"));

        List<string> frozenLoads = ["73", string.Format("{0:0.0}", 5.7)];
        if (panelWidth > GridEngine.CpuLimit)
            frozenLoads.Add("11");
        if (panelWidth > GridEngine.SlowestFrameLimit)
            frozenLoads.Add("99999 s");
        AssertNoTextIsCut(entries[6], ["DL-WALL-04", .. frozenLoads, "0 fps"]);
    }

    [AvaloniaFact]
    public void Name_ThatIsTooLong_EndsWithAnEllipsisAndMovesNoNumber()
    {
        var entries = ShowScreen(360, EngineRows.Running("DL-WALL-01"), EngineRows.Running("The engine of the long wall at the entrance")).Entries;
        var name = Part<TextBlock>(entries[2], "nameText");

        Assert.True(name.TextLayout.TextLines[0].HasCollapsed);
        Assert.True(name.Bounds.Right <= ((Control)name.Parent!).Bounds.Width);
        Assert.Equal(Part<ProgressBar>(entries[1], "gpuBar").Bounds, Part<ProgressBar>(entries[2], "gpuBar").Bounds);
    }

    [AvaloniaFact]
    public void Show_ARunningEngine_HasItsNumbersAndAGreenDot()
    {
        var entry = Show(EngineRows.Running("DL-WALL-02"));

        Assert.Equal(["DL-WALL-02", "73", string.Format("{0:0.0}", 5.7), "11", "20 ms", "60 fps"], VisibleTexts.Of(entry));
        Assert.Equal(Token("StatusSuccessBrush"), DotColor(entry));
        var vram = Part<ProgressBar>(entry, "vramBar");
        Assert.Equal(5.7 / 24, vram.Value / vram.Maximum, 0.001);
        Assert.Equal(73, Part<ProgressBar>(entry, "gpuBar").Value);
        Assert.Equal(11, Part<ProgressBar>(entry, "cpuBar").Value);
    }

    [AvaloniaFact]
    public void Show_ALateEngine_SaysHowLateInTheLastColumn()
    {
        var row = EngineRows.Running("DL-WALL-02");
        EngineRows.ShowLate(row, 7);

        var entry = Show(row);

        Assert.Equal(["DL-WALL-02", "73", string.Format("{0:0.0}", 5.7), "11", "20 ms", "7 s late"], VisibleTexts.Of(entry));
        Assert.Equal(Token("StatusWarningBrush"), DotColor(entry));
        Assert.Equal(Token("StatusWarningBrush"), ColorOfText(entry, "7 s late"));
        Assert.Equal(EngineColumn.FramesPerSecond, GridEngine.GetColumn(Part<TextBlock>(entry, "lateText")));
    }

    [AvaloniaFact]
    public void Show_AFrozenEngine_SaysTheTimeSinceItsLastFrameInOrange()
    {
        var row = EngineRows.Running("DL-WALL-02");
        var entry = Show(row);

        for (var i = 0; i < 2; i++)
        {
            EngineRows.ShowFrozen(row, 55 + i);
            TestServiceProviderFactory.Pump();
            Assert.Equal(["DL-WALL-02", "73", string.Format("{0:0.0}", 5.7), "11", $"{55 + i} s", "0 fps"], VisibleTexts.Of(entry));
            Assert.Equal(Token("StatusWarningBrush"), DotColor(entry));
            Assert.Equal(Token("StatusWarningBrush"), ColorOfText(entry, $"{55 + i} s"));
            Assert.Equal(Token("StatusWarningBrush"), ColorOfText(entry, "0 fps"));

            row.Report = EngineRows.Report;
            row.State = EngineState.Running;
            TestServiceProviderFactory.Pump();
            Assert.Equal(Token("StatusSuccessBrush"), DotColor(entry));
            Assert.NotEqual(Token("StatusWarningBrush"), ColorOfText(entry, "60 fps"));
        }
    }

    [AvaloniaFact]
    public void Show_ALostEngine_SaysHowLongAtTheEndOfTheNumbers()
    {
        var row = EngineRows.Running("DL-WALL-02");
        EngineRows.ShowLost(row, 13);

        var entries = ShowScreen(WidePanel, row).Entries;
        var entry = entries[1];

        Assert.Equal(["DL-WALL-02", "Lost 13 s"], VisibleTexts.Of(entry));
        Assert.Equal(Token("StatusDangerBrush"), DotColor(entry));
        Assert.Equal(Token("StatusDangerBrush"), ColorOfText(entry, "Lost 13 s"));
        Assert.Equal(Part<TextBlock>(entries[0], "framesPerSecondText").Bounds.Right, Part<TextBlock>(entry, "lostText").Bounds.Right);
    }

    [AvaloniaFact]
    public void RemoveButton_InEachState_KeepsItsPlaceAndWorksOnlyForALostEngine()
    {
        var row = EngineRows.Running("DL-WALL-02");
        var button = Part<ButtonIcon>(Show(row), "removeButton");
        var place = button.Bounds;
        Assert.Equal(EngineLinesScreen.Resource<double>("ControlHeightXS"), place.Width);
        Assert.Equal("Remove from the list", ToolTip.GetTip(button));

        foreach (var state in Enum.GetValues<EngineState>().Concat(Enum.GetValues<EngineState>()))
        {
            row.State = state;
            TestServiceProviderFactory.Pump();

            Assert.True(button.IsEffectivelyVisible);
            Assert.Equal(place, button.Bounds);
            Assert.Equal(state == EngineState.Lost, button.IsEffectivelyEnabled);
        }
    }

    [AvaloniaFact]
    public void Click_TheButtonOfARunningEngine_RunsNoCommand()
    {
        var removed = new List<EngineRow?>();
        var screen = new EngineLinesScreen(windows, WidePanel, new RelayCommand<EngineRow>(removed.Add), EngineRows.Running("First"), EngineRows.Running("DL-WALL-02"));

        screen.Window.Click(Part<ButtonIcon>(screen.Entries[1], "removeButton"));

        Assert.Empty(removed);
    }

    [AvaloniaFact]
    public void Show_AnUnknownEngine_IsDimmed()
    {
        var entry = Show(EngineRows.InState(EngineState.Unknown));

        Assert.Equal(["DL-WALL-01", "Unknown"], VisibleTexts.Of(entry));
        Assert.Equal(Token("IconMutedBrush"), DotColor(entry));
        Assert.Equal(EngineLinesScreen.Resource<double>("OpacityDimmed"), EngineLinesScreen.GridOf(entry).Opacity);
    }

    [AvaloniaFact]
    public void Show_AnEngineOfAnotherVersion_SaysItInOrange()
    {
        var entry = Show(EngineRows.InState(EngineState.OtherVersion));

        Assert.Equal(["DL-WALL-01", "Other version"], VisibleTexts.Of(entry));
        Assert.Equal(Token("StatusWarningBrush"), DotColor(entry));
        Assert.Equal(Token("StatusWarningBrush"), ColorOfText(entry, "Other version"));
        Assert.Equal(1, EngineLinesScreen.GridOf(entry).Opacity);
    }

    [AvaloniaFact]
    public void State_ChangesTwoTimesThroughAll_ShowsOnlyTheState()
    {
        var row = EngineRows.Running("DL-WALL-02");
        var entry = Show(row);
        var running = VisibleTexts.Of(entry);

        for (var i = 0; i < 2; i++)
        {
            EngineRows.ShowLate(row, 7 + i);
            TestServiceProviderFactory.Pump();
            Assert.Equal($"{7 + i} s late", VisibleTexts.Of(entry)[^1]);

            EngineRows.ShowLost(row, 13 + i);
            TestServiceProviderFactory.Pump();
            Assert.Equal(["DL-WALL-02", $"Lost {13 + i} s"], VisibleTexts.Of(entry));

            row.LostFor += TimeSpan.FromSeconds(1);
            TestServiceProviderFactory.Pump();
            Assert.Equal(["DL-WALL-02", $"Lost {14 + i} s"], VisibleTexts.Of(entry));

            row.Report = EngineRows.Report;
            row.State = EngineState.Running;
            TestServiceProviderFactory.Pump();
            Assert.Equal(running, VisibleTexts.Of(entry));
            Assert.Equal(Token("StatusSuccessBrush"), DotColor(entry));
            Assert.False(Part<ButtonIcon>(entry, "removeButton").IsEffectivelyEnabled);
        }
    }

    [AvaloniaFact]
    public void Report_WithAMissingNumber_ShowsNothingInItsPlace()
    {
        var row = EngineRows.Running("DL-WALL-02", EngineRows.Report with { GpuPercent = null, VramUsed = null, SlowestFrame = null });
        var entry = Show(row);

        Assert.Equal(["DL-WALL-02", "11", "60 fps"], VisibleTexts.Of(entry));
        Assert.False(Part<ProgressBar>(entry, "gpuBar").IsEffectivelyVisible);
        Assert.False(Part<ProgressBar>(entry, "vramBar").IsEffectivelyVisible);

        row.Report = null;
        TestServiceProviderFactory.Pump();
        Assert.Equal(["DL-WALL-02"], VisibleTexts.Of(entry));

        row.Report = EngineRows.Report with { GpuPercent = 0 };
        TestServiceProviderFactory.Pump();
        Assert.Contains("0", VisibleTexts.Of(entry));
    }

    [AvaloniaTheory]
    [InlineData(89.9, false)]
    [InlineData(90, true)]
    public void Load_NearItsLimit_IsOrange(double percent, bool isOrange)
    {
        var report = EngineRows.LoadedReport(percent);
        var entry = Show(EngineRows.Running("DL-WALL-02", report));

        foreach (var name in new[] { "gpuBar", "vramBar", "cpuBar" })
        {
            var bar = Part<ProgressBar>(entry, name);
            Assert.Equal(isOrange, bar.Classes.Contains("warning"));
            Assert.Equal(isOrange, ColorOf(TextOf(bar).Foreground) == Token("StatusWarningBrush"));
        }
    }

    // The list entry gives its own colour to each plain text.
    [AvaloniaFact]
    public void ColorOfAProblem_UnderThePointerAndSelected_Stays()
    {
        var late = EngineRows.Running("DL-WALL-02", EngineRows.LongestReport);
        EngineRows.ShowLate(late, 7);
        var screen = ShowScreen(WidePanel, late);
        var entry = screen.Entries[1];
        var item = ContainerOf(entry);

        void AssertColors()
        {
            Assert.Equal(Token("StatusWarningBrush"), ColorOfText(entry, "7 s late"));
            Assert.Equal(Token("StatusWarningBrush"), ColorOf(TextOf(Part<ProgressBar>(entry, "gpuBar")).Foreground));
        }

        screen.Window.MouseMove(item.TranslatePoint(new Point(20, 12), screen.Window)!.Value, RawInputModifiers.None);
        TestServiceProviderFactory.Pump();
        Assert.True(item.IsPointerOver);
        AssertColors();
        Assert.Equal(Token("ForegroundBrush"), ColorOfText(entry, "DL-WALL-02"));

        screen.List.SelectedIndex = 0;
        TestServiceProviderFactory.Pump();
        Assert.True(item.IsSelected);
        AssertColors();
        Assert.Equal(Token("ActiveForegroundBrush"), ColorOfText(entry, "DL-WALL-02"));
    }

    [AvaloniaFact]
    public void Click_TheButtonOfALostEngine_RunsTheCommandWithItsRow()
    {
        var removed = new List<EngineRow?>();
        var lost = EngineRows.Running("DL-WALL-02");
        EngineRows.ShowLost(lost, 13);
        var screen = new EngineLinesScreen(windows, WidePanel, new RelayCommand<EngineRow>(removed.Add), EngineRows.Running("First"), lost);

        PopupMouse.ClickEntry(Part<ButtonIcon>(screen.Entries[1], "removeButton"));

        Assert.Equal([lost], removed);
    }

    [AvaloniaFact]
    public void Language_ChangedTwoTimes_ChangesEachText()
    {
        var late = EngineRows.Running("DL-WALL-02");
        EngineRows.ShowLate(late, 7);
        var lost = EngineRows.Running("DL-WALL-03");
        EngineRows.ShowLost(lost, 13);
        var entries = ShowScreen(WidePanel, late, lost, EngineRows.InState(EngineState.Unknown), EngineRows.InState(EngineState.OtherVersion)).Entries;

        List<string> LastTexts() => entries.Skip(1).Select(entry => VisibleTexts.Of(entry)[^1]).ToList();

        for (var i = 0; i < 2; i++)
        {
            LanguageScope.ChangeTwoTimes(
                () => Assert.Equal(["延迟 7 秒", "丢失 13 秒", "未知", "其他版本"], LastTexts()),
                () => Assert.Equal(["7 s late", "Lost 13 s", "Unknown", "Other version"], LastTexts()));
        }
    }

    [AvaloniaTheory]
    [InlineData(EngineState.Unknown)]
    [InlineData(EngineState.Running)]
    [InlineData(EngineState.Late)]
    [InlineData(EngineState.Frozen)]
    [InlineData(EngineState.OtherVersion)]
    [InlineData(EngineState.Lost)]
    public void Height_InEachState_IsTheHeightOfAControl(EngineState state)
    {
        // A StackPanel gives no height, so the line has the height that it asks for.
        var entry = new EntryEngine { DataContext = EngineRows.InState(state) };
        windows.Add(new Window { Width = WidePanel, Content = new StackPanel { Children = { entry } } }).Show();
        TestServiceProviderFactory.Pump();

        Assert.Equal(EngineLinesScreen.Resource<double>("ControlHeightMD"), entry.Bounds.Height);
    }

    // The whole panel with 43 engines stays below 3,000. The container of the list counts too.
    [AvaloniaFact]
    public void Visuals_OfALineThatWasInEachState_AreFew()
    {
        var row = EngineRows.Running("DL-WALL-02");
        var entry = Show(row);
        foreach (var state in Enum.GetValues<EngineState>())
        {
            row.State = state;
            TestServiceProviderFactory.Pump();
        }

        var most = ContainerOf(entry).GetVisualDescendants().Count() + 1;

        Assert.True(most <= MostVisuals, $"A line has {most} visuals after each state.");
    }

    [AvaloniaFact]
    public void Bindings_WithAndWithoutNumbers_LogNoError()
    {
        var sink = new RecordingLogSink(Logger.Sink);
        var inner = Logger.Sink;
        Logger.Sink = sink;
        try
        {
            var row = EngineRows.Running("DL-WALL-02", null);
            Show(row);
            row.Report = EngineRows.Report;
            TestServiceProviderFactory.Pump();
            EngineRows.ShowLost(row, 13);
            TestServiceProviderFactory.Pump();
        }
        finally
        {
            Logger.Sink = inner;
        }

        Assert.DoesNotContain(sink.Entries, entry => entry.Area == LogArea.Binding && entry.FlattenedText.Contains(nameof(EngineRow)));
    }
}
