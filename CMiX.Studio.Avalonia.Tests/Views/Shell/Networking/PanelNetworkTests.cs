// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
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
using CMiX.Foundation.Networking.Store;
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
    private const int MostVisuals = 3000;

    private readonly TestWindows windows = new();
    private readonly IServiceProvider provider = CreateProvider();

    public void Dispose()
    {
        UiText.SetTable(Application.Current!, TextTable.English);
        windows.Dispose();
        TestServiceProviderFactory.RemoveSettingsFolderOf(provider.GetRequiredService<StudioSettingsFile>());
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
            screen.Status.Engines.SortBy(EngineColumn.GpuPercent);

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
        screen.Status.Engines.SortBy(EngineColumn.GpuPercent);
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
        screen.Status.Engines.SortBy(EngineColumn.GpuPercent);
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

    // The selected engine goes from the top to the bottom, and the list does not scroll.
    [AvaloniaFact]
    public void Selection_AndTheKeyboard_StayWithTheEngineInANewOrder()
    {
        var screen = Show(WidePanel, Engines(30));
        screen.Status.Engines.SortBy(EngineColumn.GpuPercent);
        screen.Window.Settle();
        screen.Window.Click(screen.List.ContainerFromIndex(1)!);
        screen.Window.Hover(screen.PrimaryEntry);
        var selected = screen.Status.Engines.Selected!;
        var lines = screen.List.GetRealizedContainers().ToList();
        var scroll = screen.List.GetVisualDescendants().OfType<ScrollViewer>().Single();
        Assert.Equal("DL-WALL-29", selected.Name);

        screen.ReadFor(12, EnginesTurned(30));

        Assert.Equal("DL-WALL-29", screen.Names[27]);
        Assert.Same(selected, screen.Status.Engines.Selected);
        Assert.Equal(27, screen.List.SelectedIndex);
        Assert.True(((ListBoxItem)screen.List.ContainerFromIndex(27)!).IsSelected);
        Assert.Equal(lines, screen.List.GetRealizedContainers());
        Assert.Equal(0, scroll.Offset.Y);

        screen.Window.Press(PhysicalKey.ArrowDown);
        Assert.Equal("DL-WALL-30", screen.Status.Engines.Selected!.Name);
        screen.Window.Press(PhysicalKey.ArrowUp);
        Assert.Same(selected, screen.Status.Engines.Selected);
    }

    [AvaloniaFact]
    public void Keys_InTheList_MoveTheSelection()
    {
        var screen = Show(WidePanel, Engines(30));
        screen.Window.Click(screen.List.ContainerFromIndex(2)!);

        for (var round = 0; round < 2; round++)
        {
            screen.Window.Press(PhysicalKey.End);
            Assert.Equal(28, screen.List.SelectedIndex);
            screen.Window.Press(PhysicalKey.ArrowUp);
            Assert.Equal(27, screen.List.SelectedIndex);
            screen.Window.Press(PhysicalKey.Home);
            Assert.Equal(0, screen.List.SelectedIndex);
            screen.Window.Press(PhysicalKey.ArrowDown);
            Assert.Equal(1, screen.List.SelectedIndex);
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
        var graph = screen.PlaceOf(screen.Part<GraphHistory>("trafficGraph"));
        var primaryNames = screen.PlaceOf(screen.Part<GridEngine>("primaryNames"));
        var primary = screen.PlaceOf(screen.PrimaryEntry);
        var othersNames = screen.PlaceOf(screen.Part<GridEngine>("othersNames"));
        var list = screen.PlaceOf(screen.List);

        Assert.Equal(bar.Bottom + 8, blocks[0].Top);
        Assert.All(blocks, block => Assert.Equal((frame.Left + 8, frame.Right - 8), (block.Left, block.Right)));
        Assert.Equal(8, blocks[1].Top - blocks[0].Bottom);
        Assert.Equal(8, blocks[2].Top - blocks[1].Bottom);
        foreach (var (block, first, second) in new[] { (blocks[0], facts, graph), (blocks[1], primaryNames, primary), (blocks[2], othersNames, list) })
        {
            Assert.Equal(8, first.Top - block.Top);
            Assert.Equal(24, first.Height);
            Assert.Equal(4, second.Top - first.Bottom);
            Assert.Equal(8, block.Bottom - second.Bottom);
        }

        Assert.All([facts, graph, list], part => Assert.Equal((8, 8), (part.Left - blocks[0].Left, blocks[0].Right - part.Right)));
        Assert.Equal(50, graph.Height);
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
            Assert.Equal(EngineState.Late, screen.Status.Engines.Others[3].State);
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
    private static List<TextBlock> FactTextsOf(PanelNetworkScreen screen) => screen.Part<DockPanel>("facts").GetVisualDescendants().OfType<TextBlock>()
        .Where(text => text.IsEffectivelyVisible && !string.IsNullOrEmpty(text.Text))
        .OrderBy(text => screen.PlaceOf(text).X)
        .ToList();

    [AvaloniaTheory]
    [InlineData(701, "Engines 2 running Redis 127.0.0.1:6379 Database 0 User default Response 1 ms Traffic 0 messages / s", "GPU %,VRAM GB,CPU %,Slowest Frame,FPS")]
    [InlineData(700, "Engines 2 running Redis 127.0.0.1:6379 Response 1 ms Traffic 0 messages / s", "GPU,VRAM,CPU,Frame,FPS")]
    [InlineData(521, "Engines 2 running Redis 127.0.0.1:6379 Response 1 ms Traffic 0 messages / s", "GPU,VRAM,CPU,Frame,FPS")]
    [InlineData(520, "Engines 2 Redis 127.0.0.1:6379 Traffic 0 / s", "GPU,VRAM,CPU,Frame,FPS")]
    [InlineData(420, "Engines 2 Redis 127.0.0.1:6379 Traffic 0 / s", "GPU,VRAM,CPU,FPS")]
    [InlineData(350, "Engines 2 Redis 127.0.0.1:6379 Traffic 0 / s", "GPU,VRAM,FPS")]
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
    [InlineData(521, "Engines Unknown Traffic 0 messages / s")]
    [InlineData(520, "Traffic 0 / s")]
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
        status.TrafficText = UiText.Format("{0} messages waiting", 38);
        status.TrafficShortText = UiText.Format("{0} waiting", 38);

        foreach (var column in Enum.GetValues<EngineColumn>())
        {
            status.Engines.SortBy(column);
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

        status.TrafficText = UiText.Format("{0} messages / s", 99);
        status.TrafficShortText = UiText.Format("{0} / s", 99);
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
    public void Facts_Traffic_IsAtTheRight()
    {
        var screen = Show(WidePanel, Engines(2));
        ShowFacts(screen.Status);
        screen.Window.Settle();

        var facts = screen.PlaceOf(screen.Part<DockPanel>("facts"));
        Assert.Equal(facts.Right, screen.PlaceOf(screen.Part<DockPanel>("trafficFact")).Right);
        Assert.Equal(facts.Left, screen.PlaceOf(screen.Part<DockPanel>("enginesFact")).Left);
        Assert.Equal(16, screen.PlaceOf(screen.Part<DockPanel>("redisFact")).Left - screen.PlaceOf(screen.Part<DockPanel>("enginesFact")).Right);
        Assert.Equal(Token("TextMutedBrush"), ColorOfText(screen.Part<DockPanel>("enginesFact"), "Engines"));
        Assert.Equal(Token("TextBrush"), ColorOfText(screen.Part<DockPanel>("enginesFact"), "2 running"));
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

        Assert.Equal(AllEngines, screen.Entries.Count);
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
            screen.Status.Engines.SortBy(EngineColumn.GpuPercent);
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
                Assert.Equal("渲染引擎 2 运行中 流量 0 条消息/秒", FactsOf(screen));
            },
            () =>
            {
                screen.TickFor(1);
                Assert.Equal(["Others", "GPU %", "VRAM GB", "CPU %", "Slowest Frame", "FPS"], TextsIn(screen.Part<GridEngine>("othersNames")));
                Assert.Equal("Engines 2 running Traffic 0 messages / s", FactsOf(screen));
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
                Assert.EndsWith(" Response No answer Traffic 2 messages waiting", FactsOf(screen));
                Assert.Equal(Token("StatusDangerBrush"), ColorOfText(screen.Panel, "No answer"));
                Assert.Equal(Token("StatusWarningBrush"), ColorOfText(screen.Panel, "2 messages waiting"));
                screen.SetWidth(520);
                Assert.StartsWith("Redis ", FactsOf(screen));
                Assert.EndsWith(" Traffic 2 waiting", FactsOf(screen));
                Assert.Equal(Token("StatusWarningBrush"), ColorOfText(screen.Panel, "2 waiting"));
                screen.SetWidth(WidePanel);

                memory.SimulateReconnect();
                await UntilAsync(() => screen.Status.SyncText == "In sync" && screen.Status.ResponseText.EndsWith(" ms") && peer.PendingMessages == 0);
                screen.TickFor(1);
                Assert.Contains(" ms", FactsOf(screen));
                Assert.DoesNotContain("waiting", FactsOf(screen));
            }
        }
        finally
        {
            screen.Status.Detach();
            peer.Stop();
            await peer.Stopped;
            TestServiceProviderFactory.RemoveSettingsFolderOf(ownProvider.GetRequiredService<StudioSettingsFile>());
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
