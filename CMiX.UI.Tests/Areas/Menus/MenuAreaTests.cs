// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Areas;
using CMiX.UI.Areas.Menus;
using CMiX.UI.Areas.Tree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Areas.Menus;

// The Area menu of an edge and of an area: a right press on an edge opens it, its words follow the direction, and each entry changes the tree.
public class MenuAreaTests
{
    private const double TreeRatio = 0.3;
    private const double WindowWidth = 1440;
    private const double WindowHeight = 960;
    private const double DragDistance = 120;

    private static AreaScreen Show()
    {
        var areas = new AreaScreen(TreeRatio);
        areas.Panel.LeafTemplate = new FuncDataTemplate<AreaLeaf>((leaf, _) => new Panel { Background = Brushes.Transparent });
        areas.Show(WindowWidth, WindowHeight);
        return areas;
    }

    // A right press and a release on the middle of the edge. Returns the menu of the edge.
    private static ContextMenu Open(AreaScreen areas, AreaSplit split)
    {
        var edge = areas.EdgeOf(split);
        areas.RightClick(edge);
        return Assert.IsType<ContextMenu>(areas.Panel.OpenMenuOf(edge));
    }

    private static void Click(ContextMenu menu, string id) => Click(MenuEntries.ById(menu.ItemsSource!, id));

    // A left press in the middle of the host places the split of the split mode.
    private static void Place(Window window, Control host) => PointerInput.Click(window, PointerInput.CenterOf(window, host));

    [AvaloniaFact]
    public void VerticalSplit_Clicked_StartsTheSplitModeAndKeepsTheTreeUntilALeftPress()
    {
        using var areas = Show();
        areas.MoveOver(areas.Inspector);
        var root = areas.Root;

        Click(OpenArea(areas, areas.Inspector), MenuArea.SplitVerticalId);

        Assert.Same(root, areas.Areas.Root);
        Assert.Same(areas.Inspector, areas.Inner.First);
        Assert.True(areas.Panel.Preview.Line.IsEffectivelyVisible);

        Place(areas.Window, areas.HostOf(areas.Inspector));

        var split = Assert.IsType<AreaSplit>(areas.Inner.First);
        Assert.Equal(SplitDirection.Horizontal, split.Direction);
        Assert.Equal(0.5, split.Ratio, 0.01);
        Assert.False(areas.Panel.Preview.Line.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void RightPress_OnTheEdge_OpensTheMenuAndStartsNoDrag()
    {
        using var areas = Show();
        var edge = areas.EdgeOf(areas.Root);
        var drags = 0;
        edge.DragStarted += (_, _) => drags++;
        var start = PointerInput.CenterOf(areas.Window, edge);
        var end = new Point(start.X + DragDistance, start.Y);

        areas.Window.MouseMove(start);
        Dispatcher.UIThread.RunJobs();
        areas.Window.MouseDown(start, MouseButton.Right);
        areas.Window.MouseMove(end);
        Dispatcher.UIThread.RunJobs();
        areas.Window.MouseUp(end, MouseButton.Right);
        Dispatcher.UIThread.RunJobs();

        Assert.True(areas.Panel.OpenMenuOf(edge)!.IsOpen);
        Assert.Equal(TreeRatio, areas.Root.Ratio);
        Assert.Equal(0, drags);
    }

    [AvaloniaFact]
    public void RightPress_OnTheEdgeWhileItsMenuIsOpen_BuildsANewMenuForTheAreaUnderThePointer()
    {
        using var areas = Show();
        var edge = areas.EdgeOf(areas.Root);
        var first = Open(areas, areas.Root);
        Assert.False(MenuEntries.ById(first.ItemsSource!, MenuArea.SplitHorizontalId).IsEnabled);
        areas.MoveOver(areas.Tree);

        var second = Open(areas, areas.Root);

        Assert.NotSame(first, second);
        Assert.True(second.IsOpen);
        Assert.False(first.IsOpen);
        Assert.Same(areas.Tree, areas.Panel.AreaUnderPointer);
        Assert.True(MenuEntries.ById(second.ItemsSource!, MenuArea.SplitHorizontalId).IsEnabled);
        Assert.Null(edge.ContextMenu);
        second.Close();
    }

    [AvaloniaFact]
    public void Open_AHorizontalSplit_ShowsTheEntriesWithJoinLeftAndRight()
    {
        using var areas = Show();

        var menu = Open(areas, areas.Root);
        var entries = menu.ItemsSource!.OfType<MenuItem>().ToList();

        Assert.Equal(MenuArea.Title, PopupTitle.GetText(menu));
        Assert.Equal(["Vertical Split", "Horizontal Split", "-", "Join Right", "Join Left", "Swap Areas"],
            entries.Select(entry => entry.Header));
        Assert.Equal(["area.split-vertical", "area.split-horizontal", "area.join-first", "area.join-second", "area.swap"],
            entries.Select(MenuAnchor.GetId).OfType<string>());
        Assert.Equal("Join Right", MenuEntries.ById(menu.ItemsSource!,MenuArea.JoinFirstId).Header);
        Assert.Equal("Join Left", MenuEntries.ById(menu.ItemsSource!,MenuArea.JoinSecondId).Header);
        Assert.True(MenuAnchor.GetIsAnchor(MenuEntries.ById(menu.ItemsSource!,MenuArea.SplitVerticalId)));
    }

    private static string?[] IconKeysOf(System.Collections.IEnumerable entries) =>
        entries.OfType<MenuItem>().Where(entry => MenuAnchor.GetId(entry) is not null).Select(entry => (entry.Icon as AppIcon)?.IconKey).ToArray();

    [AvaloniaFact]
    public void Open_AHorizontalSplit_GivesEveryEntryItsIcon()
    {
        using var areas = Show();

        var menu = Open(areas, areas.Root);

        Assert.Equal(new string?[] { "SplitVertical", "SplitHorizontal", "JoinRight", "JoinLeft", "Swap" }, IconKeysOf(menu.ItemsSource!));
    }

    [AvaloniaFact]
    public void Open_AVerticalSplit_GivesTheJoinEntriesTheUpAndDownIcons()
    {
        using var areas = Show();

        var menu = Open(areas, areas.Inner);

        Assert.Equal(new string?[] { "SplitVertical", "SplitHorizontal", "JoinDown", "JoinUp", "Swap" }, IconKeysOf(menu.ItemsSource!));
    }

    [AvaloniaFact]
    public void Build_AnArea_GivesEveryEntryItsIcon()
    {
        using var areas = Show();

        var menu = OpenArea(areas, areas.Inspector);

        Assert.Equal(new string?[] { "SplitVertical", "SplitHorizontal", "Maximize", "Close" }, IconKeysOf(menu.ItemsSource!));
    }

    [AvaloniaFact]
    public void Open_AVerticalSplit_ShowsJoinUpAndDown()
    {
        using var areas = Show();

        var menu = Open(areas, areas.Inner);

        Assert.Equal("Join Down", MenuEntries.ById(menu.ItemsSource!,MenuArea.JoinFirstId).Header);
        Assert.Equal("Join Up", MenuEntries.ById(menu.ItemsSource!,MenuArea.JoinSecondId).Header);
        Assert.Equal("Swap Areas", MenuEntries.ById(menu.ItemsSource!,MenuArea.SwapId).Header);
    }

    [AvaloniaFact]
    public void Open_WithNoAreaUnderThePointer_DisablesTheSplitEntries()
    {
        using var areas = Show();

        var menu = Open(areas, areas.Root);

        Assert.Null(areas.Panel.AreaUnderPointer);
        Assert.False(MenuEntries.ById(menu.ItemsSource!,MenuArea.SplitVerticalId).IsEnabled);
        Assert.False(MenuEntries.ById(menu.ItemsSource!,MenuArea.SplitHorizontalId).IsEnabled);
        Assert.True(MenuEntries.ById(menu.ItemsSource!,MenuArea.JoinFirstId).IsEnabled);
    }

    [AvaloniaFact]
    public void Open_AfterThePointerWasOverAnArea_EnablesTheSplitEntries()
    {
        using var areas = Show();
        areas.MoveOver(areas.Inspector);

        var menu = Open(areas, areas.Root);

        Assert.Same(areas.Inspector, areas.Panel.AreaUnderPointer);
        Assert.True(MenuEntries.ById(menu.ItemsSource!,MenuArea.SplitVerticalId).IsEnabled);
        Assert.True(MenuEntries.ById(menu.ItemsSource!,MenuArea.SplitHorizontalId).IsEnabled);
    }

    [AvaloniaFact]
    public void VerticalSplit_Clicked_SplitsTheAreaSideBySide()
    {
        using var areas = Show();
        areas.MoveOver(areas.Inspector);

        Click(Open(areas, areas.Root), MenuArea.SplitVerticalId);
        Place(areas.Window, areas.HostOf(areas.Inspector));

        var split = Assert.IsType<AreaSplit>(areas.Inner.First);
        Assert.Equal(SplitDirection.Horizontal, split.Direction);
        Assert.Same(areas.Inspector, split.First);
    }

    [AvaloniaFact]
    public void HorizontalSplit_Clicked_SplitsTheAreaTopToBottom()
    {
        using var areas = Show();
        areas.MoveOver(areas.Inspector);

        Click(Open(areas, areas.Root), MenuArea.SplitHorizontalId);
        Place(areas.Window, areas.HostOf(areas.Inspector));

        var split = Assert.IsType<AreaSplit>(areas.Inner.First);
        Assert.Equal(SplitDirection.Vertical, split.Direction);
        Assert.Same(areas.Inspector, split.First);
    }

    [AvaloniaFact]
    public void JoinRight_Clicked_KeepsTheFirstArea()
    {
        using var areas = Show();

        Click(Open(areas, areas.Root), MenuArea.JoinFirstId);

        Assert.Same(areas.Tree, areas.Areas.Root);
    }

    [AvaloniaFact]
    public void JoinLeft_Clicked_KeepsTheSecondArea()
    {
        using var areas = Show();
        var inner = areas.Inner;

        Click(Open(areas, areas.Root), MenuArea.JoinSecondId);

        Assert.Same(inner, areas.Areas.Root);
    }

    [AvaloniaFact]
    public void JoinUp_Clicked_KeepsTheLowerArea()
    {
        using var areas = Show();

        Click(Open(areas, areas.Inner), MenuArea.JoinSecondId);

        Assert.Same(areas.Tabs, areas.Root.Second);
    }

    [AvaloniaFact]
    public void SwapAreas_Clicked_ExchangesTheTwoAreas()
    {
        using var areas = Show();
        var inner = areas.Inner;

        Click(Open(areas, areas.Root), MenuArea.SwapId);

        Assert.Same(inner, areas.Root.First);
        Assert.Same(areas.Tree, areas.Root.Second);
        Assert.Equal(1 - TreeRatio, areas.Root.Ratio, 0.0001);
    }

    [AvaloniaFact]
    public void SwapAreas_Clicked_KeepsTheEntryUsedLastOfTheValueMenu()
    {
        using var areas = Show();
        MenuAnchor.SetLastUsed(areas.Window, "value", "value.reset");

        Click(Open(areas, areas.Root), MenuArea.SwapId);

        Assert.Equal(MenuArea.SwapId, MenuAnchor.GetLastUsed(areas.Window, "area"));
        Assert.Equal("value.reset", MenuAnchor.GetLastUsed(areas.Window, "value"));
    }

    [AvaloniaFact]
    public void CloseArea_Clicked_IsNotRemembered()
    {
        using var areas = Show();
        var menu = OpenArea(areas, areas.Inspector);

        Click(menu, MenuArea.CloseId);

        Assert.Null(MenuAnchor.GetLastUsed(areas.Window, "area"));
    }

    [AvaloniaFact]
    public void Open_TheMenuOfAnEdge_MarksTheJoinEntriesAsEntriesThatReplaceData()
    {
        using var areas = Show();

        var menu = Open(areas, areas.Root);

        Assert.True(MenuAnchor.GetReplacesData(MenuEntries.ById(menu.ItemsSource!, MenuArea.JoinFirstId)));
        Assert.True(MenuAnchor.GetReplacesData(MenuEntries.ById(menu.ItemsSource!, MenuArea.JoinSecondId)));
        Assert.False(MenuAnchor.GetReplacesData(MenuEntries.ById(menu.ItemsSource!, MenuArea.SwapId)));
    }

    private static ContextMenu OpenArea(AreaScreen areas, AreaLeaf leaf) =>
        MenuArea.Build(areas.Panel.HostOf(leaf)!, MenuArea.AreaEntries(areas.Panel, leaf));

    [AvaloniaFact]
    public void Build_AnArea_ShowsTheEntriesOfTheArea()
    {
        using var areas = Show();

        var menu = OpenArea(areas, areas.Inspector);
        var entries = menu.ItemsSource!.OfType<MenuItem>().ToList();

        Assert.Equal(MenuArea.Title, PopupTitle.GetText(menu));
        Assert.Equal(["Vertical Split", "Horizontal Split", "-", "Toggle Maximize Area", "Close Area"],
            entries.Select(entry => entry.Header));
        Assert.Equal(["area.split-vertical", "area.split-horizontal", "area.maximize", "area.close"],
            entries.Select(MenuAnchor.GetId).OfType<string>());
    }

    [AvaloniaFact]
    public void Build_WithAMaximizeGesture_ShowsTheGestureOnTheMaximizeEntry()
    {
        using var areas = Show();
        var gesture = new KeyGesture(Key.Space, KeyModifiers.Control);
        areas.Panel.MaximizeGesture = gesture;

        var menu = OpenArea(areas, areas.Inspector);

        Assert.Equal(gesture, MenuEntries.ById(menu.ItemsSource!,MenuArea.MaximizeId).InputGesture);
    }

    [AvaloniaFact]
    public void VerticalSplit_ClickedInTheAreaMenu_SplitsThatAreaAndNotTheAreaUnderThePointer()
    {
        using var areas = Show();
        areas.MoveOver(areas.Tree);

        Click(OpenArea(areas, areas.Inspector), MenuArea.SplitVerticalId);
        Place(areas.Window, areas.HostOf(areas.Inspector));

        var split = Assert.IsType<AreaSplit>(areas.Inner.First);
        Assert.Equal(SplitDirection.Horizontal, split.Direction);
        Assert.Same(areas.Inspector, split.First);
        Assert.Same(areas.Tree, areas.Root.First);
    }

    [AvaloniaFact]
    public void HorizontalSplit_ClickedInTheAreaMenu_SplitsThatAreaTopToBottom()
    {
        using var areas = Show();
        areas.MoveOver(areas.Tree);

        Click(OpenArea(areas, areas.Inspector), MenuArea.SplitHorizontalId);
        Place(areas.Window, areas.HostOf(areas.Inspector));

        var split = Assert.IsType<AreaSplit>(areas.Inner.First);
        Assert.Equal(SplitDirection.Vertical, split.Direction);
        Assert.Same(areas.Inspector, split.First);
    }

    [AvaloniaFact]
    public void ToggleMaximizeArea_Clicked_MaximizesThatArea()
    {
        using var areas = Show();
        areas.MoveOver(areas.Tree);

        Click(OpenArea(areas, areas.Inspector), MenuArea.MaximizeId);

        Assert.Same(areas.Inspector, areas.Areas.Maximized);
    }

    [AvaloniaFact]
    public void ToggleMaximizeArea_ClickedWhileAnAreaIsMaximized_RestoresTheAreas()
    {
        using var areas = Show();
        areas.Areas.MaximizeArea(areas.Inspector);
        Dispatcher.UIThread.RunJobs();

        Click(OpenArea(areas, areas.Inspector), MenuArea.MaximizeId);

        Assert.Null(areas.Areas.Maximized);
    }

    [AvaloniaFact]
    public void CloseArea_Clicked_JoinsTheParentAndKeepsTheOtherArea()
    {
        using var areas = Show();
        var root = areas.Root;

        Click(OpenArea(areas, areas.Inspector), MenuArea.CloseId);

        Assert.Same(root, areas.Areas.Root);
        Assert.Same(areas.Tabs, root.Second);
    }

    [AvaloniaFact]
    public void CloseArea_OnTheFirstArea_KeepsTheSecondArea()
    {
        using var areas = Show();
        var inner = areas.Inner;

        Click(OpenArea(areas, areas.Tree), MenuArea.CloseId);

        Assert.Same(inner, areas.Areas.Root);
    }

    [AvaloniaFact]
    public void CloseArea_OnTheRootArea_IsDisabled()
    {
        var leaf = new AreaLeaf("Tree");
        var tree = new AreaTree(leaf);
        var panel = new PanelAreas { Tree = tree };
        TestWindow.Show(panel, WindowHeight, WindowHeight);
        TestWindow.Render();

        var menu = MenuArea.Build(panel.HostOf(leaf)!, MenuArea.AreaEntries(panel, leaf));

        Assert.False(MenuEntries.ById(menu.ItemsSource!,MenuArea.CloseId).IsEnabled);
    }

    [AvaloniaFact]
    public void VerticalSplit_OnASingleRootArea_SplitsIt()
    {
        var leaf = new AreaLeaf("Tree");
        var tree = new AreaTree(leaf);
        var panel = new PanelAreas { Tree = tree };
        var window = TestWindow.Show(panel, WindowHeight, WindowHeight);
        TestWindow.Render();

        Click(MenuArea.Build(panel.HostOf(leaf)!, MenuArea.AreaEntries(panel, leaf)), MenuArea.SplitVerticalId);
        Place(window, panel.HostOf(leaf)!);

        var split = Assert.IsType<AreaSplit>(tree.Root);
        Assert.Equal(SplitDirection.Horizontal, split.Direction);
        Assert.Same(leaf, split.First);
    }

    private static readonly Dictionary<string, string> Chinese = new()
    {
        ["Area"] = "区域",
        ["Vertical Split"] = "垂直拆分",
        ["Horizontal Split"] = "水平拆分",
        ["Join Right"] = "向右合并",
        ["Join Left"] = "向左合并",
        ["Join Down"] = "向下合并",
        ["Join Up"] = "向上合并",
        ["Swap Areas"] = "交换区域",
        ["Toggle Maximize Area"] = "切换最大化区域",
        ["Close Area"] = "关闭区域",
        ["Light"] = "灯光",
    };

    private static object?[] HeadersOf(ContextMenu menu) => menu.ItemsSource!.OfType<MenuItem>().Select(entry => entry.Header).ToArray();

    [AvaloniaFact]
    public void Open_InChinese_ShowsTheChineseWords()
    {
        using var areas = Show();

        LanguageScope.Run(Chinese, () =>
        {
            var root = Open(areas, areas.Root);
            Assert.Equal("区域", PopupTitle.GetText(root));
            Assert.Equal(["垂直拆分", "水平拆分", "-", "向右合并", "向左合并", "交换区域"], HeadersOf(root));
            Assert.Equal(["垂直拆分", "水平拆分", "-", "向下合并", "向上合并", "交换区域"], HeadersOf(Open(areas, areas.Inner)));
            Assert.Equal(["垂直拆分", "水平拆分", "-", "切换最大化区域", "关闭区域"], HeadersOf(OpenArea(areas, areas.Inspector)));
        });
    }

    [AvaloniaFact]
    public void Open_InChinese_KeepsTheIdsAndTheIconKeys()
    {
        using var areas = Show();

        LanguageScope.Run(Chinese, () =>
        {
            var root = Open(areas, areas.Root).ItemsSource!;
            Assert.Equal(["area.split-vertical", "area.split-horizontal", "area.join-first", "area.join-second", "area.swap"],
                root.OfType<MenuItem>().Select(MenuAnchor.GetId).OfType<string>());
            Assert.Equal(new string?[] { "SplitVertical", "SplitHorizontal", "JoinRight", "JoinLeft", "Swap" }, IconKeysOf(root));
            Assert.Equal(new string?[] { "SplitVertical", "SplitHorizontal", "JoinDown", "JoinUp", "Swap" }, IconKeysOf(Open(areas, areas.Inner).ItemsSource!));
            Assert.Equal(new string?[] { "SplitVertical", "SplitHorizontal", "Maximize", "Close" }, IconKeysOf(OpenArea(areas, areas.Inspector).ItemsSource!));
        });
    }

    // The menu of a content in an area. Its title and its entry are names of the user.
    private static Border ContentWithNamesOfTheUser()
    {
        var content = new Border { Background = Brushes.Transparent };
        ContextMenuOpener.Attach(content, () =>
        {
            var builder = new ContextMenuTitled(content, "content", () => "Light");
            builder.Action("content.light", "Light", () => { });
            return builder.Build();
        });
        return content;
    }

    [AvaloniaFact]
    public void Open_InChineseOnAContentWithNamesOfTheUser_KeepsTheNamesAndTranslatesTheAreaEntry()
    {
        using var areas = new AreaScreen(TreeRatio);
        areas.Panel.LeafTemplate = new FuncDataTemplate<AreaLeaf>((_, _) => ContentWithNamesOfTheUser());
        areas.Show(WindowWidth, WindowHeight);
        var content = Assert.IsType<Border>(areas.HostOf(areas.Inspector).Child);

        LanguageScope.Run(Chinese, () =>
        {
            areas.RightClick(content);

            var menu = Assert.IsType<ContextMenu>(content.ContextMenu);
            Assert.Equal("Light", PopupTitle.GetText(menu));
            Assert.Equal(["Light", "-", "区域"], HeadersOf(menu));
            Assert.Equal(MenuArea.EntryId, MenuAnchor.GetId(menu.ItemsSource!.OfType<MenuItem>().Last()));
            menu.Close();
        });
    }

    private static void Click(MenuItem entry)
    {
        entry.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }
}
