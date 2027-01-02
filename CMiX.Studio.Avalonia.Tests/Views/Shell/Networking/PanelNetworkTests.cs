// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Logging;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Graphs;
using CMiX.UI.Language;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.PanelNetworkScreen;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Networking;

public class PanelNetworkTests : IDisposable
{
    private const double WidePanel = 1000;
    private const int AllEngines = 43;
    private const int LinesOfTheList = 10;
    private const int MostVisuals = 750;

    private readonly TestWindows windows = new();
    private readonly IServiceProvider provider = CreateProvider();

    public void Dispose()
    {
        UiText.SetTable(Application.Current!, TextTable.English);
        windows.Dispose();
        TestServiceProviderFactory.RemoveSettingsFolderOf(provider.GetRequiredService<SettingsFile<ConnectionSettings>>());
        provider.GetRequiredService<TempFolder>().Dispose();
    }

    private PanelNetworkScreen Show(double panelWidth, params PeerInfo[] engines)
    {
        var screen = new PanelNetworkScreen(windows, panelWidth, provider);
        if (engines.Length > 0)
            screen.Read(engines);
        return screen;
    }

    private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    private static Color Token(string key) => ColorOf(EngineLinesScreen.Resource<IBrush>(key));

    private static Color ColorOfText(Control part, string text) =>
        ColorOf(part.GetVisualDescendants().OfType<TextBlock>().Single(block => block.IsEffectivelyVisible && block.Text == text).Foreground);

    // The facts of a started peer. The next tick writes them again.
    private static void ShowFacts(NetworkStatus status)
    {
        status.RedisText = "127.0.0.1:6379";
        status.DatabaseText = "0";
        status.UserText = "default";
        status.ResponseText = "1 ms";
    }

    // The order.

    private static string[] Sorted(string down, bool isUp)
    {
        var names = down.Select(letter => letter.ToString());
        if (isUp)
            names = names.Reverse();
        return names.ToArray();
    }

    [AvaloniaTheory]
    [InlineData(EngineColumn.GpuPercent, "CDB")]
    [InlineData(EngineColumn.VramUsed, "DBC")]
    [InlineData(EngineColumn.CpuPercent, "BDC")]
    [InlineData(EngineColumn.SlowestFrame, "CBD")]
    [InlineData(EngineColumn.FramesPerSecond, "DCB")]
    [InlineData(EngineColumn.Name, "BCD")]
    public void Press_OnANameTwoTimes_SortsThenTurnsTheOrder(EngineColumn column, string down)
    {
        var report = EngineRows.Report;
        var screen = Show(WidePanel, Primary("A"),
            Engine("B", report with { GpuPercent = 10, VramUsed = 2, CpuPercent = 30, SlowestFrame = 20, FramesPerSecond = 60 }),
            Engine("C", report with { GpuPercent = 30, VramUsed = 1, CpuPercent = 10, SlowestFrame = 30, FramesPerSecond = 50 }),
            Engine("D", report with { GpuPercent = 20, VramUsed = 3, CpuPercent = 20, SlowestFrame = 10, FramesPerSecond = 40 }));
        if (column == EngineColumn.Name)
            screen.Status.Engines.Slots.SortBy(EngineColumn.GpuPercent);

        foreach (var isUp in new[] { false, true, false })
        {
            screen.Window.Click(screen.SortButtons[(int)column]);

            Assert.Equal(Sorted(down, isUp), screen.Names);
            Assert.Equal(["A", .. screen.Names], screen.Entries.Select(entry => ((EngineRow)entry.DataContext!).Name));
            var expected = SortDirection.Down;
            if (isUp)
                expected = SortDirection.Up;
            Assert.All(screen.SortButtons, button =>
                Assert.Equal(button == screen.SortButtons[(int)column] ? expected : SortDirection.None, button.Direction));
        }
    }

    [AvaloniaFact]
    public void Order_UnderThePointer_WaitsUntilThePointerLeaves()
    {
        var screen = Show(WidePanel, Engines(6));
        screen.Status.Engines.Slots.SortBy(EngineColumn.GpuPercent);
        var loads = new[] { EnginesTurned(6), Engines(6) };

        for (var round = 0; round < 2; round++)
        {
            var before = screen.Names;
            screen.Window.Hover(screen.List);
            screen.ReadFor(24, loads[round]);
            Assert.Equal(before, screen.Names);

            screen.Window.Hover(screen.PrimaryEntry);
            Assert.Equal(before, screen.Names);
            screen.TickFor(1);
            Assert.Equal(before.Reverse(), screen.Names);
        }
    }

    [AvaloniaFact]
    public void Order_AfterTheListLeftTheWindow_DoesNotWait()
    {
        var screen = Show(WidePanel, Engines(6));
        screen.Status.Engines.Slots.SortBy(EngineColumn.GpuPercent);
        var loads = new[] { EnginesTurned(6), Engines(6) };

        for (var round = 0; round < 2; round++)
        {
            var before = screen.Names;
            screen.Window.Hover(screen.List);
            screen.ReadFor(12, loads[round]);
            Assert.True(screen.List.IsPointerOver);
            Assert.Equal(before, screen.Names);

            // The tick comes before the next frame, in which Avalonia moves the pointer out.
            screen.Panel.DataContext = null;
            screen.Scroll.Content = null;
            screen.TickFor(1);
            Assert.Equal(before.Reverse(), screen.Names);

            screen.Panel.DataContext = screen.Status;
            screen.Scroll.Content = screen.Panel;
            screen.Window.Settle();
        }
    }

    // The selected engine goes from the top to the bottom, and the list does not scroll. The keyboard stays also when the user scrolls.
    [AvaloniaFact]
    public void Selection_AndTheKeyboard_StayWithTheEngineInANewOrder()
    {
        var screen = Show(WidePanel, Engines(30));
        screen.Status.Engines.Slots.SortBy(EngineColumn.GpuPercent);
        screen.Window.Settle();
        screen.Window.Click(screen.List.ContainerFromIndex(1)!);
        screen.Window.Hover(screen.PrimaryEntry);
        var selected = screen.Status.Engines.Slots.Selected!;
        Assert.Equal("DL-WALL-29", selected.Name);

        screen.ReadFor(12, EnginesTurned(30));

        Assert.Equal("DL-WALL-29", screen.Names[27]);
        Assert.Same(selected, screen.Status.Engines.Slots.Selected);
        Assert.Equal(27, screen.List.SelectedIndex);
        Assert.Null(screen.List.ContainerFromIndex(27));
        Assert.DoesNotContain(VisibleLinesOf(screen), line => line.IsSelected);
        Assert.Equal(0, ScrollOf(screen).Offset.Y);

        ScrollTo(screen, 200);
        screen.Window.Press(PhysicalKey.ArrowDown);
        Assert.Equal("DL-WALL-30", screen.Status.Engines.Slots.Selected!.Name);
        AssertSelectedLineShows(screen, 28);
        screen.Window.Press(PhysicalKey.ArrowUp);
        Assert.Same(selected, screen.Status.Engines.Slots.Selected);
    }

    // In an area of 260 the list is higher than the panel.
    [AvaloniaTheory]
    [InlineData(900)]
    [InlineData(260)]
    public void Keys_InTheList_MoveTheSelection(double panelHeight)
    {
        var screen = Show(WidePanel, Engines(30));
        screen.Window.Height = panelHeight;
        screen.Scroll.Offset = new Vector(0, 100);
        screen.Window.Settle();
        screen.Window.Click(screen.List.ContainerFromIndex(2)!);

        for (var round = 0; round < 2; round++)
        {
            screen.Window.Press(PhysicalKey.End);
            AssertSelectedLineShows(screen, 28);
            screen.Window.Press(PhysicalKey.ArrowUp);
            AssertSelectedLineShows(screen, 27);
            screen.Window.Press(PhysicalKey.Home);
            AssertSelectedLineShows(screen, 0);
            for (var index = 1; index < 13; index++)
            {
                screen.Window.Press(PhysicalKey.ArrowDown);
                AssertSelectedLineShows(screen, index);
            }
        }
    }

    // The list builds only the visible lines.

    private static ScrollViewer ScrollOf(PanelNetworkScreen screen) => screen.List.GetVisualDescendants().OfType<ScrollViewer>().Single();

    private static void ScrollTo(PanelNetworkScreen screen, double offset)
    {
        ScrollOf(screen).Offset = new Vector(0, offset);
        screen.Window.Settle();
    }

    // The lines that the user sees, from top to bottom.
    private static List<ListBoxItem> VisibleLinesOf(PanelNetworkScreen screen)
    {
        var view = screen.PlaceOf(ScrollOf(screen));
        return screen.List.GetVisualDescendants().OfType<ListBoxItem>()
            .Where(line => line.IsVisible && screen.PlaceOf(line).Bottom > view.Top && screen.PlaceOf(line).Top < view.Bottom)
            .OrderBy(line => screen.PlaceOf(line).Top).ToList();
    }

    private static EntryEngine EntryOf(Visual line) => line.GetVisualDescendants().OfType<EntryEngine>().Single();

    private static void AssertSelectedLineShows(PanelNetworkScreen screen, int index)
    {
        Assert.Equal(index, screen.List.SelectedIndex);
        var line = Assert.Single(VisibleLinesOf(screen), line => line.IsSelected);
        Assert.Same(screen.List.ContainerFromIndex(index), line);
        Assert.Same(screen.Status.Engines.Slots.Selected, EntryOf(line).DataContext);
        Assert.True(line.IsKeyboardFocusWithin);
        var view = screen.PlaceOf(ScrollOf(screen)).Intersect(screen.PlaceOf(screen.Scroll));
        Assert.InRange(screen.PlaceOf(line).Top, view.Top, view.Bottom - 24);
    }

    // The engines of each state, one after the other.
    private static PeerInfo[] EnginesOfEachState() => Engines(AllEngines).Select((engine, index) => (index % 5) switch
    {
        1 => engine with { LastAppliedId = new StreamPosition(1, 0) },
        2 => engine with { Protocol = SyncProtocol.Version + 1 },
        3 => engine with { Report = null },
        _ => engine
    }).ToArray();

    private static void ReadEachState(PanelNetworkScreen screen)
    {
        screen.Read(EnginesOfEachState());
        screen.ReadFor(10, EnginesOfEachState().Where((_, index) => index % 5 != 4).ToArray());
        Assert.Equal([EngineState.Running, EngineState.Late, EngineState.OtherVersion, EngineState.Lost],
            screen.Status.Engines.Slots.Others.Select(row => row.State).Distinct().Order());
    }

    // What the user sees in a line: its texts and bars with their places and colours, the dot and the ×.
    private static string[] LookOf(EntryEngine entry) => entry.GetVisualDescendants().OfType<Control>()
        .Where(part => part is TextBlock or ProgressBar or Ellipse or Button && part.IsEffectivelyVisible)
        .Select(part =>
        {
            var look = part switch
            {
                TextBlock text => $"{text.Text} {text.Foreground}",
                ProgressBar bar => $"{bar.Value} {bar.Maximum} {bar.Classes.Contains("warning")}",
                Ellipse dot => $"{dot.Fill}",
                _ => string.Empty
            };
            return $"{part.Name} {new Rect(part.Bounds.Size).TransformToAABB(part.TransformToVisual(entry)!.Value)} {look}";
        }).ToArray();

    // The other list builds a line for each engine and uses no line again.
    [AvaloniaFact]
    public void Scroll_ThroughEnginesOfEachState_ShowsEachLineAsANewOne()
    {
        var screen = Show(WidePanel);
        ReadEachState(screen);
        screen.Window.Hover(screen.PrimaryEntry);
        var rows = screen.Status.Engines.Slots.Others.ToArray();
        var others = new EngineLinesScreen(windows, WidePanel, null, rows.Prepend(screen.Status.Engines.Primary!).ToArray());
        var expected = others.List.GetVisualDescendants().OfType<EntryEngine>().ToDictionary(entry => entry.DataContext!, LookOf);
        Assert.Equal(rows.Length, expected.Count);

        foreach (var offset in new double[] { 0, 260, 26, 832, 13, 572, 0 })
        {
            ScrollTo(screen, offset);
            var lines = VisibleLinesOf(screen);
            Assert.Equal(rows.Skip((int)(offset / 26)).Take(lines.Count), lines.Select(line => EntryOf(line).DataContext));
            Assert.All(lines, line => Assert.Equal(expected[EntryOf(line).DataContext!], LookOf(EntryOf(line))));
        }
    }

    // 42 lines of 24 and the 41 gaps of 2 between them.
    [AvaloniaFact]
    public void Scroll_ThroughTheList_KeepsTheHeightAndTheColumns()
    {
        var screen = Show(WidePanel);
        ReadEachState(screen);
        screen.Scroll.Content = null;
        screen.Window.Settle();
        screen.Scroll.Content = screen.Panel;
        screen.Window.UpdateLayout();
        var columns = PlacesOfTheColumns(screen.Part<GridEngine>("othersNames"));

        foreach (var offset in new double[] { 0, 26, 300, 832, 417, 0 })
        {
            ScrollOf(screen).Offset = new Vector(0, offset);
            screen.Window.UpdateLayout();

            Assert.Equal(42 * 24 + 41 * 2, ScrollOf(screen).Extent.Height);
            Assert.Equal(LinesOfTheList * 26 - 2, ScrollOf(screen).Viewport.Height);
            var top = screen.PlaceOf(ScrollOf(screen)).Top - offset;
            foreach (var line in VisibleLinesOf(screen))
            {
                Assert.Equal((top + 26 * screen.List.IndexFromContainer(line), 24), (screen.PlaceOf(line).Top, line.Bounds.Height));
                Assert.Equal(columns, PlacesOfTheColumns(line.GetVisualDescendants().OfType<GridEngine>().Single()));
            }
        }
    }

    // Avalonia does not count the padding of the panel as a part of the view, so there the edge of a line can be missing.
    [AvaloniaFact]
    public void Scroll_OfALowArea_BuildsEachLineInTheView()
    {
        var screen = Show(WidePanel, Engines(AllEngines));
        screen.Window.Height = 260;
        ScrollTo(screen, 300);

        for (var offset = 0; offset <= screen.Scroll.Extent.Height - screen.Scroll.Viewport.Height; offset += 3)
        {
            screen.Scroll.Offset = new Vector(0, offset);
            screen.Window.UpdateLayout();
            var list = screen.PlaceOf(ScrollOf(screen));
            var view = list.Intersect(screen.PlaceOf(screen.Scroll).Deflate(EngineLinesScreen.Resource<Thickness>("PaddingPanel")));
            var tops = Enumerable.Range(0, 42).Select(index => list.Top - 300 + 26 * index);
            Assert.All(tops.Where(top => view.Height > 0 && top + 24 > view.Top && top < view.Bottom),
                top => Assert.Contains(VisibleLinesOf(screen), line => screen.PlaceOf(line).Top == top));
        }
    }

    private static double[] PlacesOfTheColumns(GridEngine line) => Enum.GetValues<EngineColumn>()
        .Select(column => LayoutInformation.GetPreviousArrangeBounds(line.Children.First(part => GridEngine.GetColumn(part) == column && !GridEngine.GetCoversNumbers(part)))!.Value)
        .SelectMany(place => new[] { place.Left, place.Right }).ToArray();

    [AvaloniaFact]
    public void Drag_OfTheScrollBar_GoesToTheLastLineAndBack()
    {
        var screen = Show(WidePanel, Engines(AllEngines));
        var thumb = ScrollOf(screen).GetVisualDescendants().OfType<Thumb>().Single(part => part.IsEffectivelyVisible && part.Bounds.Height > part.Bounds.Width);

        for (var round = 0; round < 2; round++)
        {
            Drag(screen, thumb, 400);
            Assert.Equal(42 * 26 - 2 - 258, ScrollOf(screen).Offset.Y);
            Assert.Equal("DL-WALL-43", ((EngineRow)EntryOf(VisibleLinesOf(screen)[^1]).DataContext!).Name);

            Drag(screen, thumb, -400);
            Assert.Equal(0, ScrollOf(screen).Offset.Y);
            Assert.Equal("DL-WALL-02", ((EngineRow)EntryOf(VisibleLinesOf(screen)[0]).DataContext!).Name);
        }
    }

    private static void Drag(PanelNetworkScreen screen, Control handle, double distance)
    {
        var start = screen.Window.CenterOf(handle);
        var end = start + new Point(0, distance);
        screen.Window.MouseMove(start);
        screen.Window.MouseDown(start, MouseButton.Left);
        screen.Window.MouseMove(end, RawInputModifiers.LeftMouseButton);
        screen.Window.MouseUp(end, MouseButton.Left);
        screen.Window.Settle();
    }

    private static void AssertWheelMovesOneLine(PanelNetworkScreen screen)
    {
        var line = Math.Round(ScrollOf(screen).Offset.Y / 26);
        for (var round = 0; round < 2; round++)
        {
            foreach (var (delta, lines) in new[] { (1, -1), (1, -2), (-1, -1), (-1, 0), (-1, 1), (-1, 2), (1, 1), (1, 0) })
            {
                screen.Window.MouseWheel(screen.Window.CenterOf(screen.List), new Vector(0, delta));
                screen.Window.Settle();
                Assert.Equal((line + lines) * 26, ScrollOf(screen).Offset.Y);
            }
        }
    }

    [AvaloniaFact]
    public void Wheel_AfterADragOfTheScrollBar_MovesOneLine()
    {
        var screen = Show(WidePanel, Engines(AllEngines));
        var thumb = ScrollOf(screen).GetVisualDescendants().OfType<Thumb>().Single(part => part.IsEffectivelyVisible && part.Bounds.Height > part.Bounds.Width);

        foreach (var distance in new[] { 60, 70, -50 })
        {
            Drag(screen, thumb, distance);
            Assert.InRange(ScrollOf(screen).Offset.Y, 3 * 26, 29 * 26);
            AssertWheelMovesOneLine(screen);
        }
    }

    [AvaloniaFact]
    public void Wheel_AfterAPressOnAProblem_MovesOneLine()
    {
        var engines = Engines(AllEngines);
        var screen = new ToolbarNetworkScreen(windows, WidePanel, provider);
        screen.Read(engines);
        screen.Read(engines.Where((_, index) => index != 27).ToArray());

        for (var round = 0; round < 2; round++)
        {
            ScrollTo(screen, round * 832);
            screen.Window.Click(screen.ProblemButton(NetworkProblemKind.Lost));
            Assert.InRange(ScrollOf(screen).Offset.Y, 3 * 26, 29 * 26);
            AssertWheelMovesOneLine(screen);
        }
    }

    // A line has another height when the pixels of the display round its margins.

    [AvaloniaTheory]
    [InlineData(1)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(1.75)]
    [InlineData(2)]
    public void Press_OnAProblemAtADisplayScale_ShowsTheWholeLine(double scale)
    {
        var engines = Engines(AllEngines);
        var screen = new ToolbarNetworkScreen(windows, WidePanel, provider);
        TestWindows.SetScale(screen.Window, scale);

        foreach (var lost in new[] { 27, 42, 1, 42 })
        {
            screen.Read(engines);
            screen.Read(engines.Where((_, index) => index != lost).ToArray());
            screen.Window.Click(screen.ProblemButton(NetworkProblemKind.Lost));

            var view = screen.PlaceOf(ScrollOf(screen));
            var line = screen.PlaceOf(screen.List.ContainerFromIndex(lost - 1)!);
            Assert.True(line.Top >= view.Top - 0.01 && line.Bottom <= view.Bottom + 0.01, $"The line {lost} at {line} is not in {view}.");
        }
    }

    [AvaloniaTheory]
    [InlineData(1)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(1.75)]
    [InlineData(2)]
    public void Wheel_AtADisplayScale_StopsAtTheTopOfALine(double scale)
    {
        var screen = Show(WidePanel, Engines(AllEngines));
        TestWindows.SetScale(screen.Window, scale);

        foreach (var delta in new[] { -1, -1, 1, -1 })
        {
            ScrollTo(screen, 600);
            for (var notch = 0; notch < 3; notch++)
            {
                screen.Window.MouseWheel(screen.Window.CenterOf(screen.List), new Vector(0, delta));
                screen.Window.Settle();

                // After a jump, Avalonia can put the lines one pixel of the display beside their place.
                var top = screen.PlaceOf(ScrollOf(screen)).Top;
                Assert.Contains(VisibleLinesOf(screen), line => Math.Abs(screen.PlaceOf(line).Top - top) < 1 / scale + 0.01);
            }
        }
    }

    // In an area of 260 the panel scrolls too.
    [AvaloniaFact]
    public void Wheel_AtAnEndOfTheList_ScrollsThePanel()
    {
        var screen = Show(WidePanel, Engines(AllEngines));
        screen.Window.Height = 260;
        screen.Window.Settle();

        foreach (var (offset, delta) in new[] { (832, -1), (0, 1), (832, -1), (0, 1) })
        {
            screen.Scroll.Offset = new Vector(0, 150);
            ScrollTo(screen, offset);
            screen.Window.MouseWheel(new Point(300, 220), new Vector(0, delta));
            screen.Window.Settle();
            Assert.Equal(offset, ScrollOf(screen).Offset.Y);
            Assert.Equal(-delta, Math.Sign(screen.Scroll.Offset.Y - 150));
        }
    }

    [AvaloniaFact]
    public void Selection_WhenItsLineLeavesTheViewAndComesBack_Stays()
    {
        var screen = Show(WidePanel, Engines(AllEngines));
        screen.Window.Click(screen.List.ContainerFromIndex(2)!);
        var selected = screen.Status.Engines.Slots.Selected;

        for (var round = 0; round < 2; round++)
        {
            ScrollTo(screen, 832);
            Assert.Same(selected, screen.Status.Engines.Slots.Selected);
            Assert.DoesNotContain(VisibleLinesOf(screen), line => line.IsSelected);

            ScrollTo(screen, 0);
            AssertSelectedLineShows(screen, 2);
        }
    }

    [AvaloniaFact]
    public void Order_WhileTheListScrollsUnderThePointer_Waits()
    {
        var screen = Show(WidePanel, Engines(AllEngines));
        screen.Status.Engines.Slots.SortBy(EngineColumn.GpuPercent);
        var loads = new[] { EnginesTurned(AllEngines), Engines(AllEngines) };

        for (var round = 0; round < 2; round++)
        {
            var before = screen.Names;
            screen.Window.Hover(screen.List);
            foreach (var delta in new[] { -3, -3, 2 })
            {
                var offset = ScrollOf(screen).Offset.Y;
                screen.Window.MouseWheel(screen.Window.CenterOf(screen.List), new Vector(0, delta));
                screen.ReadFor(12, loads[round]);
                Assert.NotEqual(offset, ScrollOf(screen).Offset.Y);
                Assert.Equal(before, screen.Names);
            }

            screen.Window.Hover(screen.PrimaryEntry);
            screen.TickFor(1);
            Assert.Equal(before.Reverse(), screen.Names);
        }
    }

    // The places.

    [AvaloniaFact]
    public void Blocks_AllThree_HaveOneRhythm()
    {
        var screen = Show(WidePanel, Engines(4));
        var blocks = new[] { "factsBlock", "primaryBlock", "othersBlock" }.Select(name => screen.PlaceOf(screen.Part<Control>(name))).ToList();
        var frame = new Rect(screen.Window.Bounds.Size).Deflate(EngineLinesScreen.Resource<Thickness>("OutlineThickness"));
        var bar = screen.PlaceOf(screen.Window.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "bar"));
        var facts = screen.PlaceOf((Control)screen.Part<DockPanel>("facts").Parent!);
        var messages = screen.PlaceOf((Control)screen.Part<Grid>("messages").Parent!);
        var primaryNames = screen.PlaceOf(screen.Part<GridEngine>("primaryNames"));
        var primary = screen.PlaceOf(screen.PrimaryEntry);
        var othersNames = screen.PlaceOf(screen.Part<GridEngine>("othersNames"));
        var list = screen.PlaceOf(screen.List);

        Assert.Equal(bar.Bottom + 8, blocks[0].Top);
        Assert.All(blocks, block => Assert.Equal((frame.Left + 8, frame.Right - 8), (block.Left, block.Right)));
        Assert.Equal(8, blocks[1].Top - blocks[0].Bottom);
        Assert.Equal(8, blocks[2].Top - blocks[1].Bottom);
        foreach (var (block, first, second) in new[] { (blocks[0], facts, messages), (blocks[1], primaryNames, primary), (blocks[2], othersNames, list) })
        {
            Assert.Equal(8, first.Top - block.Top);
            Assert.Equal(24, first.Height);
            Assert.Equal(4, second.Top - first.Bottom);
            Assert.Equal(8, block.Bottom - second.Bottom);
        }

        Assert.All([facts, messages, list], part => Assert.Equal((8, 8), (part.Left - blocks[0].Left, blocks[0].Right - part.Right)));
        Assert.Equal(24, messages.Height);
        Assert.Equal(24, primary.Height);
        var line = screen.PlaceOf(screen.List.ContainerFromIndex(0)!);
        Assert.Equal(list.Top, line.Top);
        Assert.Equal((line.Left, line.Right), (primary.Left, primary.Right));
        Assert.Equal(list.Right - 8, line.Right);
    }

    [AvaloniaTheory]
    [InlineData(340)]
    [InlineData(360)]
    [InlineData(430)]
    [InlineData(530)]
    [InlineData(710)]
    [InlineData(1000)]
    public void Columns_OfTheNamesAndTheEngines_AreAtOnePlace(double panelWidth)
    {
        var screen = Show(panelWidth, Engines(4));
        var grids = screen.Panel.GetVisualDescendants().OfType<GridEngine>().ToList();
        Assert.Equal(4 + 2, grids.Count);

        Rect PlaceIn(GridEngine grid, EngineColumn column)
        {
            var part = grid.Children.First(child => GridEngine.GetColumn(child) == column && !GridEngine.GetCoversNumbers(child));
            var place = LayoutInformation.GetPreviousArrangeBounds(part)!.Value;
            return place.TransformToAABB(grid.TransformToVisual(screen.Window)!.Value);
        }

        Assert.Equal(panelWidth - GridEngine.PanelInset, grids[0].Bounds.Width);
        foreach (var column in Enum.GetValues<EngineColumn>())
        {
            var expected = PlaceIn(grids[0], column);
            Assert.All(grids, grid => Assert.Equal((expected.X, expected.Width), (PlaceIn(grid, column).X, PlaceIn(grid, column).Width)));
        }
    }

    [AvaloniaFact]
    public void Lines_WhenEnginesGetLateOrLost_DoNotMove()
    {
        var engines = Engines(12);
        var screen = Show(WidePanel, engines);
        var parts = new[] { "factsBlock", "primaryBlock", "othersBlock" };
        List<Rect> Places() => screen.Entries.Concat(parts.Select(screen.Part<Control>)).Select(screen.PlaceOf).ToList();
        var before = Places();

        for (var round = 0; round < 2; round++)
        {
            engines[4] = engines[4] with { LastAppliedId = new StreamPosition(1, 0) };
            for (var reading = 0; reading < 5; reading++)
                screen.Read(engines);
            Assert.Equal(EngineState.Late, screen.Status.Engines.Slots.Others[3].State);
            Assert.Equal(before, Places());

            screen.Read(engines.Where((_, index) => index is not 0 and not 4 and not 6).ToArray());
            Assert.Equal(3, screen.Status.Engines.Rows.Count(row => row.State == EngineState.Lost));
            Assert.Equal(before, Places());

            engines = Engines(12);
            screen.Read(engines);
            Assert.All(screen.Status.Engines.Rows, row => Assert.Equal(EngineState.Running, row.State));
            Assert.Equal(before, Places());
        }
    }

    [AvaloniaFact]
    public void Height_OfThePanel_ComesFromItsContent()
    {
        var screen = Show(WidePanel, Engines(4));
        var height = screen.Panel.DesiredSize.Height;
        Assert.Equal(screen.PlaceOf(screen.Part<Control>("othersBlock")).Bottom - screen.PlaceOf(screen.Panel).Top, height);

        screen.Window.Height = 200;
        screen.Window.Settle();
        Assert.Equal(height, screen.Panel.DesiredSize.Height);
        Assert.True(screen.Scroll.Extent.Height > screen.Scroll.Viewport.Height);
    }

    // The widths.

    private static List<string> TextsIn(GridEngine names) =>
        names.Children.Where(part => LayoutInformation.GetPreviousArrangeBounds(part)!.Value.Width > 0)
            .SelectMany(part => part.GetSelfAndVisualDescendants().OfType<TextBlock>())
            .Where(text => text.IsEffectivelyVisible)
            .Select(text => text.Text!)
            .ToList();

    private static string FactsOf(PanelNetworkScreen screen) => string.Join(" ", FactTextsOf(screen).Select(text => text.Text));

    // From left to right.
    private static List<TextBlock> FactTextsOf(PanelNetworkScreen screen) => TextsOf(screen, "facts");

    private static List<TextBlock> TextsOf(PanelNetworkScreen screen, string part) => screen.Part<Control>(part).GetVisualDescendants().OfType<TextBlock>()
        .Where(text => text.IsEffectivelyVisible && !string.IsNullOrEmpty(text.Text))
        .OrderBy(text => screen.PlaceOf(text).X)
        .ToList();

    [AvaloniaTheory]
    [InlineData(701, "Engines 2 running Redis 127.0.0.1:6379 Database 0 User default Response 1 ms", "GPU %,VRAM GB,CPU %,Slowest Frame,FPS")]
    [InlineData(700, "Engines 2 running Redis 127.0.0.1:6379 Response 1 ms", "GPU,VRAM,CPU,Frame,FPS")]
    [InlineData(521, "Engines 2 running Redis 127.0.0.1:6379 Response 1 ms", "GPU,VRAM,CPU,Frame,FPS")]
    [InlineData(520, "Engines 2 Redis 127.0.0.1:6379", "GPU,VRAM,CPU,Frame,FPS")]
    [InlineData(440, "Engines 2 Redis 127.0.0.1:6379", "GPU,VRAM,CPU,FPS")]
    [InlineData(371, "Engines 2 Redis 127.0.0.1:6379", "GPU,VRAM,FPS")]
    public void Texts_OfANarrowPanel_AreShortOrGoAway(double panelWidth, string facts, string names)
    {
        var screen = Show(WidePanel, Engines(2));

        for (var round = 0; round < 2; round++)
        {
            screen.SetWidth(panelWidth);
            ShowFacts(screen.Status);
            screen.Window.Settle();

            Assert.Equal(facts, FactsOf(screen));
            Assert.Equal(["Primary", .. names.Split(',')], TextsIn(screen.Part<GridEngine>("primaryNames")));
            Assert.Equal(["Others", .. names.Split(',')], TextsIn(screen.Part<GridEngine>("othersNames")));
            Assert.Equal(panelWidth > GridEngine.WideLimit, ArrowOf(screen.SortButtons[0]).IsEffectivelyVisible);
            screen.SetWidth(WidePanel);
        }
    }

    private static Control ArrowOf(ButtonSort button) => button.GetVisualDescendants().OfType<Control>().Single(part => part.Name == "arrow");

    [AvaloniaTheory]
    [InlineData(521, "Engines Unknown")]
    [InlineData(520, "")]
    public void Facts_WithNoReadingAndNoRedis_ShowNoCaptionAlone(double panelWidth, string facts)
    {
        var screen = Show(panelWidth);

        Assert.Equal(facts, FactsOf(screen));
    }

    [AvaloniaFact]
    public void Sort_InANarrowPanel_MarksTheColumnWithItsColour()
    {
        var screen = Show(600, Engines(3));

        screen.Window.Click(screen.SortButtons[(int)EngineColumn.CpuPercent]);
        screen.Window.Hover(screen.PrimaryEntry);

        Assert.All(screen.SortButtons, button => Assert.False(ArrowOf(button).IsEffectivelyVisible));
        Assert.Equal(Token("TextBrush"), ColorOfText(screen.Part<GridEngine>("othersNames"), "CPU"));
        Assert.Equal(Token("TextMutedBrush"), ColorOfText(screen.Part<GridEngine>("othersNames"), "GPU"));
        Assert.Equal(Token("TextMutedBrush"), ColorOfText(screen.Part<GridEngine>("primaryNames"), "CPU"));
        Assert.Equal(Token("TextBrush"), ColorOfText(screen.Part<GridEngine>("primaryNames"), "Primary"));
    }

    public static TheoryData<double, string> WidthsAndLanguages()
    {
        var data = new TheoryData<double, string>();
        foreach (var width in new[] { 340.0, 360, 430, 520, 530, 700, 710, 1000 })
        {
            foreach (var language in LanguageChoice.All)
                data.Add(width, language.Code);
        }

        return data;
    }

    private static void AssertNotCut(TextBlock text)
    {
        Assert.False(text.TextLayout.TextLines.Any(line => line.HasCollapsed), $"{text.Text} ends with an ellipsis.");
        var needed = text.TextLayout.WidthIncludingTrailingWhitespace + text.Padding.Left + text.Padding.Right;
        Assert.True(needed <= text.Bounds.Width + 0.01, $"{text.Text} needs {needed} and has {text.Bounds.Width}.");
    }

    [AvaloniaTheory]
    [MemberData(nameof(WidthsAndLanguages))]
    public void Texts_InEachLanguage_AreNotCutAndDoNotTouch(double panelWidth, string language)
    {
        UiText.SetTable(Application.Current!, LanguageChoice.All.Single(choice => choice.Code == language).Table());
        var screen = Show(panelWidth, Engines(2));
        var status = screen.Status;
        ShowFacts(status);
        status.ResponseText = UiText.Of("No answer");

        foreach (var column in Enum.GetValues<EngineColumn>())
        {
            status.Engines.Slots.SortBy(column);
            screen.Window.Settle();
            var names = screen.SortButtons.Where(button => button.Bounds.Width > 0 && button.Bounds.X < screen.Part<GridEngine>("othersNames").Bounds.Width);
            foreach (var button in names)
            {
                var place = screen.PlaceOf(button);
                var shown = button.GetVisualDescendants().OfType<Control>().Where(part => part.Name is "caption" or "arrow" && part.IsEffectivelyVisible);
                Assert.All(shown, part => Assert.True(place.Contains(screen.PlaceOf(part)), $"{part.Name} of {button.Caption} leaves its place."));
                Assert.All(shown.Where(part => part.Name == "arrow"), arrow => Assert.Equal(16, arrow.Bounds.Width));
                AssertNotCut(button.GetVisualDescendants().OfType<TextBlock>().Single(part => part.Name == "caption"));
            }
        }

        // The longest facts come only while Redis is gone. Then the address can be shorter.
        var texts = FactTextsOf(screen);
        Assert.All(texts.Where(text => text.Text != status.RedisText), AssertNotCut);
        AssertApart(screen, texts);

        status.ResponseText = "99 ms";
        screen.Window.Settle();
        texts = FactTextsOf(screen);
        Assert.Contains(texts, text => text.Text == status.RedisText);
        Assert.All(texts, AssertNotCut);
        AssertApart(screen, texts);
    }

    private static void AssertApart(PanelNetworkScreen screen, List<TextBlock> texts)
    {
        var places = texts.Select(screen.PlaceOf).ToList();
        Assert.All(places.Zip(places.Skip(1)), pair => Assert.True(pair.Second.X - pair.First.Right >= 4, "Two texts of the facts touch."));
        Assert.True(places[^1].Right <= screen.PlaceOf(screen.Part<DockPanel>("facts")).Right);
    }

    [AvaloniaFact]
    public void Facts_InAWidePanel_StartAtTheLeftWithOneGap()
    {
        var screen = Show(WidePanel, Engines(2));
        ShowFacts(screen.Status);
        screen.Window.Settle();

        Assert.Equal(screen.PlaceOf(screen.Part<DockPanel>("facts")).Left, screen.PlaceOf(screen.Part<DockPanel>("enginesFact")).Left);
        Assert.Equal(16, screen.PlaceOf(screen.Part<DockPanel>("redisFact")).Left - screen.PlaceOf(screen.Part<DockPanel>("enginesFact")).Right);
        Assert.Equal(Token("TextMutedBrush"), ColorOfText(screen.Part<DockPanel>("enginesFact"), "Engines"));
        Assert.Equal(Token("TextBrush"), ColorOfText(screen.Part<DockPanel>("enginesFact"), "2 running"));
    }

    // The messages.

    private static string MessagesOf(PanelNetworkScreen screen) => string.Join(" ", TextsOf(screen, "messages").Select(text => text.Text));

    [AvaloniaTheory]
    [MemberData(nameof(WidthsAndLanguages))]
    public void Messages_WithTheLongestTexts_AreNotCutAndMoveNoGraph(double panelWidth, string language)
    {
        UiText.SetTable(Application.Current!, LanguageChoice.All.Single(choice => choice.Code == language).Table());
        var screen = Show(panelWidth, Engines(2));
        var status = screen.Status;
        var graphs = new[] { "sentGraph", "receivedGraph" }.Select(name => screen.Part<GraphHistory>(name)).ToList();
        var before = graphs.Select(screen.PlaceOf).ToList();
        Assert.All(graphs, graph => Assert.True(graph.IsEffectivelyVisible));
        Assert.Equal(screen.PlaceOf(screen.Part<Grid>("messages")).Right, screen.PlaceOf(screen.Part<DockPanel>("receivedFact")).Right);
        Assert.Equal(before[0].Width, before[1].Width, 1.0);
        Assert.True(before[0].Width >= (panelWidth < 430 ? 16 : 40), $"The graph of Sent has {before[0].Width}.");

        for (var round = 0; round < 2; round++)
        {
            foreach (var isWaiting in new[] { true, false })
            {
                status.Traffic.IsSentWaiting = isWaiting;
                status.Traffic.SentText = isWaiting ? "99999" : UiText.Format("{0} / s", 99999);
                status.Traffic.ReceivedText = UiText.Format("{0} / s", 99999);
                screen.Window.Settle();

                var texts = TextsOf(screen, "messages");
                Assert.Equal(4, texts.Count);
                Assert.All(texts, AssertNotCut);
                Assert.All(texts, text => Assert.All(graphs, graph => Assert.False(screen.PlaceOf(text).Intersects(screen.PlaceOf(graph)))));
                Assert.Equal(before, graphs.Select(screen.PlaceOf));
            }
        }
    }

    [AvaloniaFact]
    public void Messages_InAWidePanel_AreTwoEqualHalvesWithTheGraphFirst()
    {
        var screen = Show(WidePanel, Engines(2));

        var parts = new[] { "sentGraph", "sentFact", "receivedGraph", "receivedFact" }.Select(name => screen.PlaceOf(screen.Part<Control>(name))).ToList();
        Assert.Equal("Sent 0 / s Received 0 / s", MessagesOf(screen));
        Assert.All(parts.Zip(parts.Skip(1)), pair => Assert.Equal(8, pair.Second.Left - pair.First.Right));
        Assert.All(new[] { parts[0], parts[2] }, graph => Assert.Equal(24, graph.Height));
        Assert.Equal(parts[0].Width, parts[2].Width, 1.0);
        Assert.Equal(parts[1].Width, parts[3].Width);
    }

    // The primary.

    [AvaloniaFact]
    public void Primary_ThatIsMissing_ShowsOrangeOnlyWhenEnginesRun()
    {
        var screen = Show(WidePanel);
        var block = screen.Part<Control>("primaryBlock");
        var entry = screen.PrimaryEntry;
        var height = block.Bounds.Height;
        Color Dot() => ColorOf(entry.GetVisualDescendants().OfType<Ellipse>().Single(dot => dot.IsEffectivelyVisible).Fill);

        for (var round = 0; round < 2; round++)
        {
            Assert.Equal(["Unknown"], VisibleTexts.Of(entry));
            Assert.Equal(Token("IconMutedBrush"), Dot());
            Assert.NotEqual(Token("StatusWarningBrush"), ColorOfText(entry, "Unknown"));
            Assert.Equal(height, block.Bounds.Height);

            screen.Read();
            Assert.Equal(["No primary"], VisibleTexts.Of(entry));
            Assert.Equal(Token("IconMutedBrush"), Dot());
            Assert.NotEqual(Token("StatusWarningBrush"), ColorOfText(entry, "No primary"));
            Assert.Equal(height, block.Bounds.Height);

            screen.Read(Engine("B"));
            Assert.Equal(["No primary"], VisibleTexts.Of(entry));
            Assert.Equal(Token("StatusWarningBrush"), Dot());
            Assert.Equal(Token("StatusWarningBrush"), ColorOfText(entry, "No primary"));
            screen.Window.Hover(entry);
            Assert.Equal(Token("StatusWarningBrush"), ColorOfText(entry, "No primary"));
            Assert.Equal(height, block.Bounds.Height);

            screen.Read(Primary("A"), Engine("B"));
            Assert.Equal("A", VisibleTexts.Of(entry)[0]);
            Assert.Equal(height, block.Bounds.Height);

            screen.Status.Engines.Clear();
            screen.Status.Tick();
            screen.Window.Settle();
        }
    }

    [AvaloniaTheory]
    [InlineData("DL-WALL-01")]
    [InlineData("DL-WALL-03")]
    public void Press_OnTheCloseOfALostEngine_RemovesItUntilItComesBack(string name)
    {
        var engines = Engines(4);
        var screen = Show(WidePanel, engines);

        for (var round = 0; round < 2; round++)
        {
            screen.Read(engines.Where(engine => engine.Name != name).ToArray());
            var entry = screen.Entries.Single(entry => entry.DataContext is EngineRow row && row.Name == name);
            screen.Window.Click(entry.GetVisualDescendants().OfType<ButtonIcon>().Single(button => button.Name == "removeButton"));
            Assert.DoesNotContain(screen.Status.Engines.Rows, row => row.Name == name);
            Assert.DoesNotContain(name, VisibleTexts.Of(screen.Panel));

            screen.Read(engines);
            Assert.Contains(name, VisibleTexts.Of(screen.Panel));
            Assert.Equal(name == "DL-WALL-01", VisibleTexts.Of(screen.PrimaryEntry).Contains(name));
        }
    }

    [AvaloniaFact]
    public void Surface_OfAnEngine_ShowsOnlyUnderThePointerAndWhenSelected()
    {
        var screen = Show(WidePanel, Engines(4));
        var item = (ListBoxItem)screen.List.ContainerFromIndex(1)!;
        static Color SurfaceOf(ListBoxItem entry) =>
            ((ISolidColorBrush)entry.GetVisualDescendants().OfType<Border>().First(border => border.Name == "root").Background!).Color;

        for (var round = 0; round < 2; round++)
        {
            Assert.Equal(0, SurfaceOf(item).A);
            Assert.Equal(0, SurfaceOf(screen.PrimaryEntry).A);

            screen.Window.Hover(item);
            Assert.Equal(Token("EntryHoverBrush"), SurfaceOf(item));

            screen.Window.Hover(screen.PrimaryEntry);
            Assert.Equal(Token("EntryHoverBrush"), SurfaceOf(screen.PrimaryEntry));

            screen.List.SelectedIndex = 1;
            screen.Window.Settle();
            Assert.Equal(Token("EntrySelectedBrush"), SurfaceOf(item));

            screen.List.SelectedIndex = -1;
            screen.Window.Hover(screen.Part<GridEngine>("othersNames"));
        }
    }

    // The height of the list.

    [AvaloniaFact]
    public void Resize_OfTheList_IsKeptForTheNextPanel()
    {
        var settings = provider.GetRequiredService<InterfaceState>();
        var screen = Show(WidePanel, Engines(4));
        var handle = screen.List.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "resizeBorder");
        double HeightOf(PanelNetworkScreen shown) => shown.List.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "Bd").Bounds.Height;
        Assert.Equal(10 * 26 - 2, HeightOf(screen));

        foreach (var (entries, count) in new[] { (3, 13), (-20, 5) })
        {
            var start = screen.Window.CenterOf(handle);
            var end = start + new Point(0, entries * 26);
            screen.Window.MouseMove(start);
            screen.Window.MouseDown(start, MouseButton.Left);
            screen.Window.MouseMove(end, RawInputModifiers.LeftMouseButton);
            screen.Window.MouseUp(end, MouseButton.Left);
            screen.Window.Settle();

            Assert.Equal(count, settings.EngineListCount);
            Assert.Equal(count * 26 - 2, HeightOf(screen));
            Assert.Equal(count * 26 - 2, HeightOf(Show(WidePanel)));
        }
    }

    // The whole panel.

    [AvaloniaFact]
    public void Visuals_WithAllTheEngines_AreFew()
    {
        var engines = Engines(AllEngines);
        var screen = Show(WidePanel, engines);

        var count = screen.Panel.GetSelfAndVisualDescendants().Count();

        Assert.InRange(screen.Entries.Count, 1 + LinesOfTheList, 3 + LinesOfTheList);
        Assert.True(count <= MostVisuals, $"The panel has {count} visuals.");
    }

    [AvaloniaFact]
    public void Bindings_InEachCase_LogNoError()
    {
        var inner = Logger.Sink;
        var sink = new RecordingLogSink(inner);
        Logger.Sink = sink;
        try
        {
            var screen = Show(WidePanel);
            screen.Read(Engines(4));
            screen.Read(Engines(4)[1..]);
            screen.Status.RemoveLostCommand.Execute(screen.Status.Engines.Primary);
            screen.Status.Engines.Slots.SortBy(EngineColumn.GpuPercent);
            screen.Read(Engines(AllEngines));
            ScrollTo(screen, 832);
            ScrollTo(screen, 0);
            screen.SetWidth(400);
            screen.Read();
            screen.Read(Engines(4));
            screen.Scroll.Content = null;
            screen.Window.Settle();
        }
        finally
        {
            Logger.Sink = inner;
        }

        Assert.DoesNotContain(sink.Entries.Select(entry => $"{entry.Area}: {entry.FlattenedText}"), text => text.StartsWith(LogArea.Binding));
    }

    [AvaloniaFact]
    public void Language_ChangedTwoTimes_ChangesTheNamesAndTheCaptions()
    {
        var screen = Show(WidePanel, Engines(2));

        LanguageScope.ChangeTwoTimes(
            () =>
            {
                screen.TickFor(1);
                Assert.Equal(["主引擎", "GPU %", "VRAM GB", "CPU %", "最慢帧", "FPS"], TextsIn(screen.Part<GridEngine>("primaryNames")));
                Assert.Equal(["其他", "GPU %", "VRAM GB", "CPU %", "最慢帧", "FPS"], TextsIn(screen.Part<GridEngine>("othersNames")));
                Assert.Equal("渲染引擎 2 运行中", FactsOf(screen));
                Assert.Equal("发送 0 条/秒 接收 0 条/秒", MessagesOf(screen));
            },
            () =>
            {
                screen.TickFor(1);
                Assert.Equal(["Others", "GPU %", "VRAM GB", "CPU %", "Slowest Frame", "FPS"], TextsIn(screen.Part<GridEngine>("othersNames")));
                Assert.Equal("Engines 2 running", FactsOf(screen));
            });

        Assert.Equal("Yanıt", LanguageChoice.Turkish.Table().Of("Network|Response"));
    }

    // Redis stops while the panel shows.

    [AvaloniaFact]
    public async Task Facts_WhenRedisStops_SayItInTheirColours()
    {
        var memory = new InMemorySyncStore();
        var ownProvider = CreateProvider(services =>
            services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => _ => new WrappingSyncStore(memory)));
        var peer = ownProvider.GetRequiredService<SyncPeer>();
        var screen = new PanelNetworkScreen(windows, WidePanel, ownProvider);
        try
        {
            peer.Timings = SyncTimings.Default with { StoreCheckInterval = TimeSpan.FromMilliseconds(20), RetryDelay = TimeSpan.FromMilliseconds(10) };
            screen.Status.Attach();
            peer.StartAsStudio(ownProvider.GetRequiredService<ControlMessenger>(),
                action => Dispatcher.UIThread.Post(action),
                SyncOptions.Defaults with { KeyPrefix = "cmix:test-panelnetwork", Role = "studio" });
            await UntilAsync(() => screen.Status.SyncText == "In sync" && screen.Status.ResponseText.EndsWith(" ms"));

            for (var round = 0; round < 2; round++)
            {
                memory.SimulateDisconnect("It was not possible to connect.");
                await UntilAsync(() => screen.Status.ResponseText == "No answer");
                peer.SendMessage(new MessageValueChanged());
                peer.SendMessage(new MessageValueChanged());
                Dispatcher.UIThread.RunJobs();
                screen.TickFor(7);

                Assert.StartsWith("Engines Unknown Redis ", FactsOf(screen));
                Assert.EndsWith(" Response No answer", FactsOf(screen));
                Assert.Equal("Not sent 2 Received 0 / s", MessagesOf(screen));
                Assert.Equal(Token("StatusDangerBrush"), ColorOfText(screen.Panel, "No answer"));
                Assert.Equal(Token("StatusWarningBrush"), ColorOfText(screen.Part<Control>("sentFact"), "Not sent"));
                screen.SetWidth(520);
                Assert.StartsWith("Redis ", FactsOf(screen));
                Assert.Equal("Not sent 2 Received 0 / s", MessagesOf(screen));
                Assert.Equal(Token("StatusWarningBrush"), ColorOfText(screen.Part<Control>("sentFact"), "Not sent"));
                screen.SetWidth(WidePanel);

                memory.SimulateReconnect();
                await UntilAsync(() => screen.Status.SyncText == "In sync" && screen.Status.ResponseText.EndsWith(" ms") && peer.PendingMessages == 0);
                screen.TickFor(1);
                Assert.Contains(" ms", FactsOf(screen));
                Assert.DoesNotContain("Not sent", MessagesOf(screen));
            }
        }
        finally
        {
            screen.Status.Detach();
            peer.Stop();
            await peer.Stopped;
            TestServiceProviderFactory.RemoveSettingsFolderOf(ownProvider.GetRequiredService<SettingsFile<ConnectionSettings>>());
            ownProvider.GetRequiredService<TempFolder>().Dispose();
        }
    }

    private static async Task UntilAsync(Func<bool> condition)
    {
        var watch = Stopwatch.StartNew();
        while (!condition())
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20), "The condition did not come.");
            await Task.Delay(5);
        }
    }
}
