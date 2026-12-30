// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.Studio.Avalonia.Views.Tree.Input;
using CMiX.UI.Areas.Menus;
using CMiX.UI.Controls.Parts;
using CMiX.UI.KeyHints;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Placement;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using static CMiX.Studio.Avalonia.Tests.Support.TreeTestScreen;
using Blur = CMiX.Core.Texturing.Filters.Blur;
using Entity = CMiX.Core.Entities.Entity;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree.Input;

// The menus of the tree: a key opens at the cursor entry, a right click at the pointer. The kind of an entry gives its menu.
public class TreeMenusTests : IDisposable
{
    private sealed record Scene : TreeMainScreen
    {
        public Scene(TreeMainScreen shown) : base(shown) { }

        public ContextMenu? Menu => View.Menu;
        public EntryTree EntryOf(TreeNode node) => Assert.IsType<EntryTree>(View.Entries.EntryOf(node));
    }

    private Scene? screen;
    private readonly TestWindows windows = new();

    public void Dispose()
    {
        if (screen is null)
            return;

        screen.Menu?.Close();
        screen.View.MenuAddPanel.Close();
        windows.Dispose();
        Dispatcher.UIThread.RunJobs();
    }

    // One composition with three layers. The first layer is selected. The focus is on its entry.
    private Scene Show()
    {
        KeyHintPointer.Start();
        screen = new Scene(TreeMainScreen.Show(windows, panel: PanelChoice.Tree));
        screen.Tree.SelectedNode = screen.LayerNode(0);
        Settle(screen.Window);
        screen.EntryOf(screen.LayerNode(0)).Focus();
        Settle(screen.Window);
        return screen;
    }

    // The user holds Shift before A, and Shift stays down.
    private static void PressShiftA(Scene screen)
    {
        screen.Window.KeyPressQwerty(PhysicalKey.ShiftLeft, RawInputModifiers.Shift);
        screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);
    }

    // Down moves the cursor away from the selected entry. The pointer rests on the last layer, away from the cursor entry.
    private static TreeNode MoveCursorDown(Scene screen)
    {
        screen.Window.MouseMove(screen.Window.CenterOf(screen.EntryOf(screen.LayerNode(2))));
        screen.Window.Press(PhysicalKey.ArrowDown);
        var cursor = screen.Tree.CursorNode!;
        Assert.NotSame(screen.Tree.SelectedNode, cursor);
        Assert.NotSame(screen.LayerNode(2), cursor);
        return cursor;
    }

    // The visible panel of the menu, without the margin of the shadow.
    private static Rect MenuBox(Scene screen)
    {
        var frame = screen.Menu!.GetVisualDescendants().OfType<PopupFrame>().First();
        var origin = frame.TranslatePoint(default, screen.Window)!.Value;
        return new Rect(origin.X + PopupFrame.ShadowMargin.Left, origin.Y + PopupFrame.ShadowMargin.Top,
            frame.Bounds.Width - PopupFrame.ShadowMargin.Left - PopupFrame.ShadowMargin.Right,
            frame.Bounds.Height - PopupFrame.ShadowMargin.Top - PopupFrame.ShadowMargin.Bottom);
    }

    private static string? MenuTitle(Scene screen) => PopupTitle.GetText(screen.Menu!);

    // A key opens the menu under the cursor: the anchor entry of the menu is on the middle of the tree entry.
    private static void AssertMenuOnEntry(Scene screen, TreeNode node)
    {
        Assert.True(screen.Menu?.IsOpen);
        Assert.Equal(node.Header, MenuTitle(screen));
        var middle = TreeEntryAnchor.CenterOf(screen.EntryOf(node), screen.Window)!.Value;
        var anchor = screen.Menu!.Items.OfType<MenuItem>().Single(MenuAnchor.GetIsAnchor);
        var anchorMiddle = anchor.TranslatePoint(new Point(anchor.Bounds.Width / 2, anchor.Bounds.Height / 2), screen.Window)!.Value;
        Assert.Equal(middle.Y, anchorMiddle.Y, 0.51);
        Assert.True(MenuBox(screen).Contains(middle));
    }

    // The pointer on the middle of the tree, under the entries.
    private static Point PointOnTree(Scene screen)
    {
        var view = screen.View;
        var point = view.TranslatePoint(new Point(view.Bounds.Width / 2, view.Bounds.Height / 2), screen.Window)!.Value;
        screen.Window.MouseMove(point);
        Settle(screen.Window);
        Assert.True(view.IsPointerOver);
        return point;
    }

    // The tree keeps the keys while the pointer is outside the window.
    private static void PointOutsideTheWindow(Scene screen)
    {
        screen.Window.MouseMove(new Point(-50, -50));
        Settle(screen.Window);
        Assert.False(screen.View.IsPointerOver);
    }

    private static Control AddEntry(Scene screen, string text) => PanelAddEntries.Reveal(screen.Window, screen.View.MenuAddPanel, text);

    private static Point SearchFieldMiddle(Scene screen)
    {
        var search = screen.View.MenuAddPanel.List.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "PART_Search");
        return screen.Window.CenterOf(search);
    }

    // The anchor entry of the menu is on the point, and the point is inside the menu.
    private static void AssertMenuOnPoint(Scene screen, TreeNode node, Point point)
    {
        Assert.True(screen.Menu?.IsOpen);
        Assert.Equal(node.Header, MenuTitle(screen));
        var anchor = screen.Menu!.Items.OfType<MenuItem>().Single(MenuAnchor.GetIsAnchor);
        var anchorMiddle = anchor.TranslatePoint(new Point(anchor.Bounds.Width / 2, anchor.Bounds.Height / 2), screen.Window)!.Value;
        Assert.Equal(point.Y, anchorMiddle.Y, 0.51);
        Assert.True(MenuBox(screen).Contains(point));
    }

    [AvaloniaFact]
    public void ShiftA_PointerOverTheTree_PutsTheSearchFieldOnThePointer()
    {
        var screen = Show();
        var pointer = PointOnTree(screen);

        PressShiftA(screen);
        Settle(screen.Window);

        Assert.True(screen.View.MenuAddPanel.IsOpen);
        var field = SearchFieldMiddle(screen);
        Assert.Equal(pointer.X, field.X, 1.5);
        Assert.Equal(pointer.Y, field.Y, 1.5);
    }

    // The + of the toolbar opens the panel with no search field, then closes it.
    private static void OpenAndCloseThePanelOfThePlus(Scene screen)
    {
        screen.View.GetVisualDescendants().OfType<ToolbarProjectTree>().Single().IsVisible = true;
        Settle(screen.Window);
        var plus = screen.View.GetVisualDescendants().OfType<Button>().First(button => button.Name == "addButton");
        screen.Window.Click(plus);
        Settle(screen.Window);
        Assert.False(screen.View.MenuAddPanel.List.ShowsSearch);

        screen.View.MenuAddPanel.Close();
        Settle(screen.Window);
        screen.EntryOf(screen.LayerNode(0)).Focus();
        Settle(screen.Window);
    }

    // The search field shows and is the first part of the list.
    private static void AssertSearchFieldAtTheTop(Scene screen)
    {
        var list = screen.View.MenuAddPanel.List;
        var search = list.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "PART_Search");
        Assert.True(screen.View.MenuAddPanel.IsOpen);
        Assert.True(search.IsEffectivelyVisible);
        Assert.Equal(list.TranslatePoint(default, screen.Window)!.Value.Y, search.TranslatePoint(default, screen.Window)!.Value.Y, 0.51);
    }

    [AvaloniaFact]
    public void ShiftA_AfterThePanelOfThePlus_ShowsTheSearchFieldAtTheTop()
    {
        var screen = Show();
        OpenAndCloseThePanelOfThePlus(screen);
        PointOnTree(screen);

        PressShiftA(screen);
        Settle(screen.Window);

        AssertSearchFieldAtTheTop(screen);
    }

    [AvaloniaFact]
    public void ShiftA_AfterAPick_PutsTheSearchFieldOnThePointer()
    {
        var screen = Show();
        PointOnTree(screen);
        PressShiftA(screen);
        Settle(screen.Window);
        screen.Window.Click(AddEntry(screen, "Entity"));
        Settle(screen.Window);
        Assert.False(screen.View.MenuAddPanel.IsOpen);
        screen.Tree.SelectedNode = screen.LayerNode(0);
        Settle(screen.Window);
        var pointer = PointOnTree(screen);

        PressShiftA(screen);
        Settle(screen.Window);

        Assert.True(screen.View.MenuAddPanel.IsOpen);
        Assert.Same(screen.View.MenuAddPanel.List.SearchField, screen.View.MenuAddPanel.AnchorEntry);
        var field = SearchFieldMiddle(screen);
        Assert.Equal(pointer.Y, field.Y, 1.5);
    }

    [AvaloniaFact]
    public void ShiftA_PointerOutsideTheWindow_PutsTheSearchFieldOnTheMiddleOfTheTargetEntry()
    {
        var screen = Show();
        MoveCursorDown(screen);
        PointOutsideTheWindow(screen);

        PressShiftA(screen);
        Settle(screen.Window);

        Assert.True(screen.View.MenuAddPanel.IsOpen);
        var middle = TreeEntryAnchor.CenterOf(screen.EntryOf(screen.Tree.TargetNode!), screen.Window)!.Value;
        var field = SearchFieldMiddle(screen);
        Assert.Equal(middle.X, field.X, 1.5);
        Assert.Equal(middle.Y, field.Y, 1.5);
    }

    [AvaloniaFact]
    public void W_PointerOverTheTree_OpensTheMenuOfTheTargetOnThePointer()
    {
        var screen = Show();
        var pointer = PointOnTree(screen);

        screen.Window.Press(PhysicalKey.W);

        AssertMenuOnPoint(screen, screen.Tree.TargetNode!, pointer);
    }

    [AvaloniaFact]
    public void W_PointerOutsideTheWindow_OpensTheMenuOnTheTargetEntry()
    {
        var screen = Show();
        MoveCursorDown(screen);
        PointOutsideTheWindow(screen);

        screen.Window.Press(PhysicalKey.W);

        AssertMenuOnEntry(screen, screen.Tree.TargetNode!);
    }

    [AvaloniaFact]
    public void ContextMenuKey_AfterDown_OpensTheMenuOnTheFocusedEntry()
    {
        var screen = Show();
        var cursor = MoveCursorDown(screen);
        Assert.True(screen.EntryOf(cursor).IsFocused);

        screen.Window.Press(PhysicalKey.ContextMenu);

        AssertMenuOnEntry(screen, cursor);
    }

    [AvaloniaFact]
    public void ContextMenuKey_AfterADuplicate_OpensTheMenuOfTheCopy()
    {
        var screen = Show();
        screen.Window.Press(PhysicalKey.D, RawInputModifiers.Shift);
        Settle(screen.Window);
        var copy = screen.Tree.SelectedNode!;
        Assert.Same(screen.LayerNode(1), copy);

        screen.Window.Press(PhysicalKey.ContextMenu);
        Settle(screen.Window);

        AssertMenuOnEntry(screen, copy);

        PrefabEntries(screen).Single(entry => Equals(entry.Header, "Duplicate"))
            .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Settle(screen.Window);

        Assert.Equal(5, screen.Composition.LayerManager.ManagerData.Items.Count);
        Assert.Same(copy, screen.LayerNode(1));
        Assert.Same(screen.LayerNode(2), screen.Tree.SelectedNode);
    }

    [AvaloniaFact]
    public void RightClick_SelectedEntryAfterDown_OpensTheMenuAtThePointerAndMovesTheCursorThere()
    {
        var screen = Show();
        var selected = screen.Tree.SelectedNode!;
        MoveCursorDown(screen);
        var point = screen.Window.CenterOf(screen.EntryOf(selected));

        screen.Window.RightClick(point);

        Assert.Same(selected, screen.Tree.CursorNode);
        Assert.Same(selected, screen.Tree.SelectedNode);
        Assert.True(screen.Menu?.IsOpen);
        Assert.Equal(selected.Header, MenuTitle(screen));
        Assert.True(MenuBox(screen).Contains(point));
    }

    [AvaloniaFact]
    public void RightClick_AnEntryInChinese_HasTheShownNameAsTitle()
    {
        var screen = Show();
        var node = screen.LayerNode(2);
        ((IPrefab)node.Item!).Name.Value = "Scene.002";
        Settle(screen.Window);

        LanguageScope.RunInChinese(() =>
        {
            screen.Window.RightClick(screen.Window.CenterOf(screen.EntryOf(node)));
            Assert.Equal("场景.002", MenuTitle(screen));
        });
    }

    [AvaloniaFact]
    public void RightClick_AnEntryOutsideTheSelection_SelectsItAndGroupTakesOnlyThatEntry()
    {
        var screen = Show();
        var stack = screen.Composition.LayerManager.ManagerData.Items;
        var (first, second, third) = (stack[0], stack[1], stack[2]);

        screen.Window.RightClick(screen.Window.CenterOf(screen.EntryOf(screen.LayerNode(2))));

        Assert.Same(third, screen.Tree.SelectedNode!.Item);
        Assert.Equal(new[] { screen.LayerNode(2) }, screen.Tree.SelectedNodes);
        Assert.Equal(screen.LayerNode(2).Header, MenuTitle(screen));

        PrefabEntries(screen).Single(item => Equals(item.Header, "Group")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Settle(screen.Window);

        Assert.Equal(3, stack.Count);
        Assert.Same(first, stack[0]);
        Assert.Same(second, stack[1]);
        var group = screen.Tree.SelectedNode!;
        Assert.Same(stack[2], group.Item);
        Assert.NotSame(third, group.Item);
        Assert.Contains(group.Children, row => ReferenceEquals(row.Item, third));
        Assert.DoesNotContain(group.Children, row => ReferenceEquals(row.Item, first));
    }

    [AvaloniaFact]
    public void DuplicateItem_FromTheKeyAndTheRowMenu_ShowsTheCopy()
    {
        var screen = Show();
        var stack = screen.Composition.LayerManager.ManagerData.Items;
        screen.Tree.Inspect(screen.LayerNode(0));

        screen.Window.Press(PhysicalKey.D, RawInputModifiers.Shift);
        Settle(screen.Window);
        Assert.Equal(4, stack.Count);
        Assert.Same(stack[1], screen.Tree.InspectedNode!.Item);

        screen.Window.RightClick(screen.Window.CenterOf(screen.EntryOf(screen.LayerNode(3))));
        PrefabEntries(screen).Single(item => Equals(item.Header, "Duplicate")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Settle(screen.Window);
        Assert.Equal(5, stack.Count);
        Assert.Same(stack[4], screen.Tree.InspectedNode!.Item);
        Assert.Same(stack[4], screen.Tree.SelectedNode!.Item);
    }

    [AvaloniaFact]
    public void RightClick_AnEntryOfTheSelection_KeepsTheSelectionAndMovesTheCursorThere()
    {
        var screen = Show();
        var (first, third) = (screen.LayerNode(0), screen.LayerNode(2));
        screen.Tree.AddToSelection(third);
        Settle(screen.Window);

        screen.Window.RightClick(screen.Window.CenterOf(screen.EntryOf(third)));

        Assert.Equal(new[] { first, third }, screen.Tree.SelectedNodes);
        Assert.Same(third, screen.Tree.SelectedNode);
        screen.Menu!.Close();

        screen.Window.RightClick(screen.Window.CenterOf(screen.EntryOf(first)));

        Assert.Equal(new[] { first, third }, screen.Tree.SelectedNodes);
        Assert.Same(third, screen.Tree.SelectedNode);
        Assert.Same(first, screen.Tree.CursorNode);
        Assert.Equal(first.Header, MenuTitle(screen));
    }

    [AvaloniaFact]
    public void RightClick_UnderTheEntries_OpensTheMenuOfTheProject()
    {
        var screen = Show();
        var last = screen.EntryOf(screen.LayerNode(2));
        var under = last.TranslatePoint(new Point(last.Bounds.Width / 2, last.Bounds.Height * 3), screen.Window)!.Value;

        screen.Window.RightClick(under);

        Assert.True(screen.Menu?.IsOpen);
        Assert.Equal("Project", MenuTitle(screen));
    }

    private static void RemoveAsPeer(Scene screen, Layer layer)
    {
        using (screen.Provider.GetRequiredService<ChangeOrigins>().Enter(ChangeOrigin.Peer))
            screen.Composition.LayerManager.RemoveItem(layer);
        Settle(screen.Window);
    }

    [AvaloniaFact]
    public void Rebuild_TheItemOfTheOpenMenuRemoved_ClosesTheMenu()
    {
        var screen = Show();
        for (var time = 0; time < 2; time++)
        {
            screen.Window.RightClick(screen.Window.CenterOf(screen.EntryOf(screen.LayerNode(0))));
            var menu = screen.Menu!;
            Assert.True(menu.IsOpen);

            RemoveAsPeer(screen, screen.Layer(0));

            Assert.False(menu.IsOpen);
        }
    }

    [AvaloniaFact]
    public void Rebuild_AnotherItemRemoved_KeepsTheMenuOpen()
    {
        var screen = Show();
        screen.Window.RightClick(screen.Window.CenterOf(screen.EntryOf(screen.LayerNode(0))));
        var title = MenuTitle(screen);

        for (var time = 0; time < 2; time++)
        {
            RemoveAsPeer(screen, screen.Layer(1));

            Assert.True(screen.Menu!.IsOpen);
            Assert.Equal(title, MenuTitle(screen));
        }
    }

    // The menu of the project has no item, so no removal closes it.
    [AvaloniaFact]
    public void Rebuild_AnItemRemovedUnderTheMenuOfTheProject_KeepsTheMenuOpen()
    {
        var screen = Show();
        var layer = screen.Layer(0);
        screen.Window.RightClick(screen.Window.CenterOf(screen.EntryOf(screen.LayerNode(0))));
        screen.Menu!.Close();
        Settle(screen.Window);
        RightClickUnderTheEntries(screen);
        Assert.Equal("Project", MenuTitle(screen));

        RemoveAsPeer(screen, layer);

        Assert.True(screen.Menu!.IsOpen);
    }

    // The entries that ContextMenuPrefab builds: no line, and not the Area entry that every menu gets.
    private static MenuItem[] PrefabEntries(Scene screen) =>
        screen.Menu!.Items.OfType<MenuItem>().Where(item => !Equals(item.Header, "-") && !Equals(item.Header, MenuArea.Title)).ToArray();

    // Every entry is greyed. A click on a greyed entry changes no item of the project.
    private static void AssertGreysEveryEntry(Scene screen)
    {
        Assert.True(screen.Menu?.IsOpen);
        var greyed = PrefabEntries(screen);
        Assert.NotEmpty(greyed);
        Assert.All(greyed, item => Assert.False(item.IsEffectivelyEnabled));

        var compositions = screen.ViewModel.Project.CompositionManager.ManagerData.Items.ToArray();
        var layers = screen.Composition.LayerManager.ManagerData.Items.ToArray();
        greyed.Single(item => Equals(item.Header, "Duplicate")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Settle(screen.Window);

        Assert.Equal(compositions, screen.ViewModel.Project.CompositionManager.ManagerData.Items);
        Assert.Equal(layers, screen.Composition.LayerManager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Open_TheSpaceMenu_GreysEveryEntry()
    {
        var screen = Show();
        var last = screen.EntryOf(screen.LayerNode(2));
        var under = last.TranslatePoint(new Point(last.Bounds.Width / 2, last.Bounds.Height * 3), screen.Window)!.Value;

        screen.Window.RightClick(under);

        Assert.Equal("Project", MenuTitle(screen));
        AssertGreysEveryEntry(screen);
    }

    private static readonly Dictionary<string, string> Chinese = new()
    {
        ["Project"] = "项目",
        ["Group"] = "编组",
        ["Delete"] = "删除",
        ["Area"] = "区域",
        ["Light"] = "灯光",
    };

    private static void RightClickUnderTheEntries(Scene screen)
    {
        var last = screen.EntryOf(screen.LayerNode(2));
        screen.Window.RightClick(last.TranslatePoint(new Point(last.Bounds.Width / 2, last.Bounds.Height * 3), screen.Window)!.Value);
    }

    [AvaloniaFact]
    public void Open_InChinese_ShowsTheChineseWords()
    {
        var screen = Show();

        LanguageScope.Run(Chinese, () =>
        {
            RightClickUnderTheEntries(screen);
            Assert.Equal("项目", MenuTitle(screen));
            Assert.Contains(screen.Menu!.Items.OfType<MenuItem>(), item => Equals(item.Header, "区域"));
            screen.Menu.Close();
            Settle(screen.Window);

            screen.Window.RightClick(screen.Window.CenterOf(screen.EntryOf(screen.LayerNode(0))));
            var headers = PrefabEntries(screen).Select(item => item.Header).ToList();
            Assert.Contains("编组", headers);
            Assert.Contains("删除", headers);
        });
    }

    private static List<(string? Id, string? Icon)> IdsAndIconKeys(Scene screen) =>
        screen.Menu!.Items.OfType<MenuItem>().Select(item => (MenuAnchor.GetId(item), (item.Icon as AppIcon)?.IconKey)).ToList();

    [AvaloniaFact]
    public void Open_InChinese_KeepsTheIdsAndTheIconKeys()
    {
        var screen = Show();
        var layer = screen.Window.CenterOf(screen.EntryOf(screen.LayerNode(0)));
        screen.Window.RightClick(layer);
        var english = IdsAndIconKeys(screen);
        screen.Menu!.Close();
        Settle(screen.Window);

        LanguageScope.Run(Chinese, () =>
        {
            screen.Window.RightClick(layer);
            Assert.Equal(english, IdsAndIconKeys(screen));
        });
        Assert.Contains(english, entry => entry.Id == ShortcutCommands.TreeGroup);
    }

    [AvaloniaFact]
    public void Open_InChineseOnAnItemWithANameOfTheUser_KeepsTheName()
    {
        var screen = Show();
        screen.Layer(0).Name.Value = "Light";
        Settle(screen.Window);

        LanguageScope.Run(Chinese, () =>
        {
            screen.Window.RightClick(screen.Window.CenterOf(screen.EntryOf(screen.LayerNode(0))));
            Assert.Equal("Light", MenuTitle(screen));
        });
    }

    [AvaloniaFact]
    public void Open_TheSpaceMenuAndTheMenuOfAGroup_HoldTheAreaEntry()
    {
        var screen = Show();
        var last = screen.EntryOf(screen.LayerNode(2));
        var under = last.TranslatePoint(new Point(last.Bounds.Width / 2, last.Bounds.Height * 3), screen.Window)!.Value;

        screen.Window.RightClick(under);
        Assert.True(screen.Menu!.Items.OfType<MenuItem>().Single(item => Equals(item.Header, MenuArea.Title)).IsEffectivelyEnabled);
        screen.Menu.Close();
        Settle(screen.Window);

        screen.Window.RightClick(screen.Window.CenterOf(screen.EntryOf(screen.CompositionNode.Children[0])));
        Assert.True(screen.Menu!.Items.OfType<MenuItem>().Single(item => Equals(item.Header, MenuArea.Title)).IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void Open_TheMenuOfALayerAndTheSpaceMenu_HaveNoAddEntry()
    {
        var screen = Show();
        screen.Window.Press(PhysicalKey.W);
        Assert.DoesNotContain(PrefabEntries(screen), item => Equals(item.Header, "Add"));
        screen.Menu!.Close();
        Settle(screen.Window);
        var last = screen.EntryOf(screen.LayerNode(2));
        var under = last.TranslatePoint(new Point(last.Bounds.Width / 2, last.Bounds.Height * 3), screen.Window)!.Value;

        screen.Window.RightClick(under);

        Assert.Equal("Project", MenuTitle(screen));
        Assert.DoesNotContain(PrefabEntries(screen), item => Equals(item.Header, "Add"));
    }

    [AvaloniaFact]
    public void W_BeforeAnyUse_OpensTheMenuOnDuplicate()
    {
        var screen = Show();
        PointOnTree(screen);

        screen.Window.Press(PhysicalKey.W);

        var anchor = screen.Menu!.Items.OfType<MenuItem>().Single(MenuAnchor.GetIsAnchor);
        Assert.Equal("Duplicate", anchor.Header);
    }

    [AvaloniaFact]
    public void CtrlRight_OnTheCursorEntry_OpensNothing()
    {
        var screen = Show();

        screen.Window.Press(PhysicalKey.ArrowRight, RawInputModifiers.Control);
        Settle(screen.Window);

        Assert.False(screen.View.MenuAddPanel.IsOpen);
    }

    [AvaloniaFact]
    public void Show_TheNewTree_HidesTheToolbarAndShowsTheIdleHintsInTheFooter()
    {
        var screen = Show();
        var toolbar = screen.View.GetVisualDescendants().OfType<ToolbarProjectTree>().Single();
        var strip = screen.Window.GetVisualDescendants().OfType<KeyHintStrip>().Single();

        Assert.False(toolbar.IsVisible);
        Assert.Equal(TreeHintMode.Idle, screen.View.HintMode);
        Assert.Equal(new[] { "move", "select", "open", "menu", "add", "inspect", "undo" }, Words(screen));
        Assert.False(screen.View.IsVisualAncestorOf(strip));
        Assert.True(strip.TranslatePoint(default, screen.Window)!.Value.Y
                    >= screen.View.TranslatePoint(new Point(0, screen.View.Bounds.Height), screen.Window)!.Value.Y);
    }

    private static string[] Words(Scene screen) => KeyHintSource.GetHints(screen.View)!.Select(hint => hint.Words).ToArray();

    [AvaloniaFact]
    public void W_TheMenuOpens_ShowsNoHintsThenTheIdleHintsAgain()
    {
        var screen = Show();

        screen.Window.Press(PhysicalKey.W);
        Assert.True(screen.Menu!.IsOpen);
        Assert.Null(KeyHintPointer.GetContent(screen.Window));

        screen.Menu!.Close();
        Settle(screen.Window);

        Assert.Equal(TreeHintMode.Idle, screen.View.HintMode);
        Assert.Equal("move", Words(screen)[0]);
    }

    [Fact]
    public void MenuKindOf_ALayerAndAComposition_IsComposable()
    {
        var scene = CreateScene([2], s => AddKinds(s.Layer));

        Assert.Equal(EntryMenuKind.Composable, TreeMenuKind.Of(scene.LayerNodeOfA(0)));
        Assert.Equal(EntryMenuKind.Composable, TreeMenuKind.Of(scene.NodeA));
    }

    [Fact]
    public void MenuKindOf_AnItemOfALayer_IsSlot()
    {
        var scene = CreateScene([2], s => AddKinds(s.Layer));

        Assert.Equal(EntryMenuKind.Slot, TreeMenuKind.Of(scene.Rows<EntitiesGroup>(0)[0]));
    }

    // The Add menu opens on the pointer over the tree, with the row as the target.
    private static void OpenAddAt(Scene screen, TreeNode? row)
    {
        screen.Tree.SelectedNode = row;
        Settle(screen.Window);
        PointOnTree(screen);
        PressShiftA(screen);
        Settle(screen.Window);
        Assert.True(screen.View.MenuAddPanel.IsOpen);
    }

    private static TextBox SearchBoxOf(Scene screen) =>
        screen.View.MenuAddPanel.List.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "PART_Search");

    // Types the text, presses the keys and lets them go, with no wait between them.
    private static void TypeAndEnterAtOnce(Scene screen, string text, RawInputModifiers modifiers)
    {
        SearchBoxOf(screen).Text = text;
        screen.Window.KeyPressQwerty(PhysicalKey.Enter, modifiers);
        screen.Window.KeyReleaseQwerty(PhysicalKey.Enter, modifiers);
    }

    // A held Enter: the system sends the key down again and again, then one key up.
    private static void HoldEnter(Scene screen, RawInputModifiers modifiers)
    {
        for (var i = 0; i < 4; i++)
        {
            screen.Window.KeyPressQwerty(PhysicalKey.Enter, modifiers);
            Settle(screen.Window);
        }

        screen.Window.KeyReleaseQwerty(PhysicalKey.Enter, modifiers);
        Settle(screen.Window);
    }

    private static void TypeAndEnter(Scene screen, string text, RawInputModifiers modifiers)
    {
        TypeAndEnterAtOnce(screen, text, modifiers);
        Settle(screen.Window);
    }

    private static void AssertOpenWithAnEmptyField(Scene screen)
    {
        Assert.True(screen.View.MenuAddPanel.IsOpen);
        Assert.Equal(string.Empty, SearchBoxOf(screen).Text ?? string.Empty);
        Assert.True(SearchBoxOf(screen).IsFocused);
    }

    private static Type[] FiltersOf(Layer scene) => scene.TextureModifierManager.ManagerData.Items.Select(item => item.GetType()).ToArray();

    private static Point PanelPlace(Scene screen) => screen.View.MenuAddPanel.Card.TranslatePoint(default, screen.Window)!.Value;

    private static Entity AddEntityTo(Layer scene, string name)
    {
        scene.ModelEntityManager.AddItem(typeof(Entity));
        var entity = (Entity)scene.ModelEntityManager.ManagerData.SelectedItem!;
        entity.Name.Value = name;
        return entity;
    }

    [AvaloniaFact]
    public void Pick_WithControlTwice_AddsTwoItemsAndStaysOpen()
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));
        var place = PanelPlace(screen);
        screen.Undo.Clear();

        TypeAndEnter(screen, "blur", RawInputModifiers.Control);
        AssertOpenWithAnEmptyField(screen);
        Assert.IsType<Blur>(screen.Tree.SelectedNode!.Item);
        Assert.Equal(1, screen.Undo.StepCount);
        Assert.Equal(place, PanelPlace(screen));

        TypeAndEnter(screen, "mosaic", RawInputModifiers.Control);
        AssertOpenWithAnEmptyField(screen);
        Assert.IsType<Mosaic>(screen.Tree.SelectedNode!.Item);
        Assert.Equal(2, screen.Undo.StepCount);
        Assert.Equal(place, PanelPlace(screen));

        Assert.Equal([typeof(Blur), typeof(Mosaic)], FiltersOf(screen.Layer(0)));
    }

    [AvaloniaFact]
    public void Hold_ControlEnter_AddsOneItemUntilEnterGoesUp()
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));
        screen.Undo.Clear();
        SearchBoxOf(screen).Text = "blur";

        HoldEnter(screen, RawInputModifiers.Control);
        AssertOpenWithAnEmptyField(screen);
        Assert.Equal([typeof(Blur)], FiltersOf(screen.Layer(0)));
        Assert.Equal(1, screen.Undo.StepCount);

        TypeAndEnter(screen, "mosaic", RawInputModifiers.Control);
        Assert.Equal([typeof(Blur), typeof(Mosaic)], FiltersOf(screen.Layer(0)));
    }

    [AvaloniaFact]
    public void Hold_EnterOnAnExistingEntry_OpensItsListAndAddsNothing()
    {
        var screen = Show();
        AddEntityTo(screen.Layer(1), "Rock");
        Settle(screen.Window);
        OpenAddAt(screen, screen.LayerNode(0));
        SearchBoxOf(screen).Text = "existing";

        HoldEnter(screen, RawInputModifiers.None);

        Assert.Equal(["Rock"], screen.View.MenuAddPanel.List.VisibleTexts);
        Assert.Empty(screen.Layer(0).ModelEntityManager.ManagerData.Items);
    }

    // The repeats of the key go to the tree behind the closed menu.
    [AvaloniaFact]
    public void Hold_Enter_AddsOneItemAndChangesNothingInTheTree()
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));
        screen.Undo.Clear();
        SearchBoxOf(screen).Text = "blur";

        HoldEnter(screen, RawInputModifiers.None);

        Assert.False(screen.View.MenuAddPanel.IsOpen);
        Assert.Equal([typeof(Blur)], FiltersOf(screen.Layer(0)));
        Assert.Same(screen.Layer(0).TextureModifierManager.ManagerData.Items[0], screen.Tree.SelectedNode!.Item);
        Assert.Equal(1, screen.Undo.StepCount);
    }

    // The toggle hides the new filter, so the cursor stays on another row than the selection. The next Enter opens the cursor row.
    [AvaloniaFact]
    public void Hold_EnterWithTheNewItemHiddenByAToggle_KeepsTheSelectionUntilEnterGoesUp()
    {
        var screen = Show();
        screen.View.ViewSettings!.ShowsFilters = false;
        Settle(screen.Window);
        var cursor = MoveCursorDown(screen);
        var selected = screen.Tree.SelectedNode;
        PressShiftA(screen);
        Settle(screen.Window);
        SearchBoxOf(screen).Text = "blur";
        screen.Undo.Clear();

        HoldEnter(screen, RawInputModifiers.None);

        Assert.Equal(1, screen.Undo.StepCount);
        Assert.Same(cursor, screen.Tree.CursorNode);
        Assert.Same(selected, screen.Tree.SelectedNode);

        screen.Window.Press(PhysicalKey.Enter);
        Assert.Same(cursor, screen.Tree.SelectedNode);
    }

    // The + has the focus again when the menu closes.
    [AvaloniaFact]
    public void Hold_EnterInTheMenuOfThePlus_AddsOneItem()
    {
        var screen = Show();
        screen.View.GetVisualDescendants().OfType<ToolbarProjectTree>().Single().IsVisible = true;
        Settle(screen.Window);
        screen.Window.Click(screen.View.GetVisualDescendants().OfType<Button>().First(button => button.Name == "addButton"));
        Settle(screen.Window);
        screen.Undo.Clear();

        HoldEnter(screen, RawInputModifiers.None);

        Assert.Equal(1, screen.Undo.StepCount);
        Assert.False(screen.View.MenuAddPanel.IsOpen);
    }

    // The second add goes next to the first new row, not to the end of the list.
    [AvaloniaFact]
    public void Pick_WithControlTwiceWithNoWait_AddsTheSecondItemNextToTheFirst()
    {
        var screen = Show();
        var filters = screen.Layer(0).TextureModifierManager;
        filters.AddItem(typeof(Ascii));
        filters.AddItem(typeof(Anaglyph));
        Settle(screen.Window);
        OpenAddAt(screen, screen.LayerNode(0).Children.Single(row => row.Item is Ascii));

        TypeAndEnterAtOnce(screen, "blur", RawInputModifiers.Control);
        TypeAndEnterAtOnce(screen, "mosaic", RawInputModifiers.Control);
        Settle(screen.Window);

        Assert.Equal([typeof(Ascii), typeof(Blur), typeof(Mosaic), typeof(Anaglyph)], FiltersOf(screen.Layer(0)));
        AssertOpenWithAnEmptyField(screen);
    }

    [AvaloniaFact]
    public void Click_WithControl_AddsAndKeepsTheFocusInTheSearchField()
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));
        SearchBoxOf(screen).Text = "camera";
        Settle(screen.Window);
        var at = screen.Window.CenterOf(screen.View.MenuAddPanel.List.EntryVisuals[0]);

        screen.Window.MouseMove(at);
        screen.Window.MouseDown(at, MouseButton.Left, RawInputModifiers.Control);
        screen.Window.MouseUp(at, MouseButton.Left, RawInputModifiers.Control);
        Settle(screen.Window);

        Assert.Single(screen.Layer(0).CameraManager.ManagerData.Items);
        AssertOpenWithAnEmptyField(screen);
    }

    // The list of the menu shows what the new row takes: a camera takes Orbit, a scene does not.
    [AvaloniaFact]
    public void Pick_WithControl_ShowsTheAddsOfTheNewRow()
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));
        Assert.DoesNotContain("Orbit", screen.View.MenuAddPanel.List.VisibleTexts);

        TypeAndEnter(screen, "camera", RawInputModifiers.Control);

        Assert.Contains("Orbit", screen.View.MenuAddPanel.List.VisibleTexts);
    }

    [AvaloniaFact]
    public void Pick_WithControlFromThePlus_StaysOpen()
    {
        var screen = Show();
        screen.View.GetVisualDescendants().OfType<ToolbarProjectTree>().Single().IsVisible = true;
        Settle(screen.Window);
        screen.Window.Click(screen.View.GetVisualDescendants().OfType<Button>().First(button => button.Name == "addButton"));
        Settle(screen.Window);
        var before = screen.Composition.LayerManager.ManagerData.Items.Count;

        screen.Window.Press(PhysicalKey.ArrowDown);
        screen.Window.Press(PhysicalKey.Enter, RawInputModifiers.Control);
        Settle(screen.Window);

        Assert.True(screen.View.MenuAddPanel.IsOpen);
        Assert.Equal(before + 1, screen.Composition.LayerManager.ManagerData.Items.Count);
    }

    [AvaloniaFact]
    public void ShiftA_AfterAPickByEnter_OpensAgainWithNoClick()
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));
        TypeAndEnter(screen, "blur", RawInputModifiers.None);
        Assert.False(screen.View.MenuAddPanel.IsOpen);
        Assert.IsType<Blur>(screen.Tree.SelectedNode!.Item);

        PressShiftA(screen);
        Settle(screen.Window);

        AssertOpenWithAnEmptyField(screen);
    }

    // The group has a row in the root stack and a row under the entity that wears it.
    [AvaloniaTheory]
    [InlineData(RawInputModifiers.None)]
    [InlineData(RawInputModifiers.Control)]
    public void Add_InAGroupThatAnEntityWears_SelectsTheRowUnderTheUsedOwner(RawInputModifiers modifiers)
    {
        var screen = Show();
        screen.ViewModel.Project.CompositionManager.AddItem(typeof(Composition));
        var worn = screen.ViewModel.Project.CompositionManager.ManagerData.Items.OfType<Composition>().Last();
        AddEntityTo(screen.Layer(0), "Sphere").Texture.DiffuseTexture.TextureManager.AddExistingItem(worn);
        Settle(screen.Window);
        var rows = TreeWalk.AllEntries(screen.Tree.Roots).Where(row => ReferenceEquals(row.Item, worn)).ToList();
        Assert.Equal(2, rows.Count);

        foreach (var row in rows)
        {
            OpenAddAt(screen, row);
            TypeAndEnter(screen, "mosaic", modifiers);

            Assert.IsType<Mosaic>(screen.Tree.SelectedNode!.Item);
            Assert.Same(row, screen.Tree.SelectedNode.Parent);
            screen.View.MenuAddPanel.Close();
            Settle(screen.Window);
        }
    }

    [AvaloniaTheory]
    [InlineData(RawInputModifiers.None)]
    [InlineData(RawInputModifiers.Control)]
    public void Add_AModifierWithTheToggleOff_KeepsTheSelectedRow(RawInputModifiers modifiers)
    {
        var screen = Show();
        Assert.False(screen.View.ViewSettings!.ShowsModifiers);
        var row = screen.LayerNode(0);
        var shown = screen.LayerNode(1);
        screen.Tree.Inspect(shown);
        OpenAddAt(screen, row);
        screen.Undo.Clear();

        TypeAndEnter(screen, "alpha modifier", modifiers);
        Assert.Same(shown, screen.Tree.InspectedNode);

        Assert.Single(screen.Layer(0).ModifierManager.ManagerData.Items);
        Assert.Same(row, screen.Tree.SelectedNode);
        Assert.Same(row, screen.Tree.TargetNode);
        Assert.Equal(1, screen.Undo.StepCount);

        // The next add starts from that row.
        if (modifiers == RawInputModifiers.None)
            OpenAddAt(screen, row);
        TypeAndEnter(screen, "blur", modifiers);
        Assert.Equal([typeof(Blur)], FiltersOf(screen.Layer(0)));
    }

    [AvaloniaFact]
    public void Add_AModifierWithTheToggleOn_SelectsTheModifier()
    {
        var screen = Show();
        screen.View.ViewSettings!.ShowsModifiers = true;
        OpenAddAt(screen, screen.LayerNode(0));

        TypeAndEnter(screen, "alpha modifier", RawInputModifiers.None);

        Assert.Same(screen.Layer(0).ModifierManager.ManagerData.Items[0], screen.Tree.SelectedNode!.Item);
    }

    [AvaloniaFact]
    public void Click_AnExistingEntry_KeepsTheFocusInTheSearchField()
    {
        var screen = Show();
        AddEntityTo(screen.Layer(1), "Rock");
        Settle(screen.Window);
        OpenAddAt(screen, screen.LayerNode(0));

        screen.Window.Click(AddEntry(screen, "Existing Entity"));
        Settle(screen.Window);

        Assert.Equal(["Rock"], screen.View.MenuAddPanel.List.VisibleTexts);
        AssertOpenWithAnEmptyField(screen);
    }

    // Rock and Tree are in the second scene. The first scene takes them one after the other.
    [AvaloniaFact]
    public void Pick_WithControlInTheSubList_StaysInTheSubListWithoutTheAddedItem()
    {
        var screen = Show();
        var rock = AddEntityTo(screen.Layer(1), "Rock");
        var tree = AddEntityTo(screen.Layer(1), "Tree");
        Settle(screen.Window);
        OpenAddAt(screen, screen.LayerNode(0));
        TypeAndEnter(screen, "existing entity", RawInputModifiers.None);
        var list = screen.View.MenuAddPanel.List;
        Assert.Equal(["Rock", "Tree"], list.VisibleTexts);

        TypeAndEnter(screen, "rock", RawInputModifiers.Control);
        AssertOpenWithAnEmptyField(screen);
        Assert.Equal("Existing Entity", list.OpenedItem!.Text);
        Assert.Equal(["Tree"], list.VisibleTexts);
        Assert.Same(rock, screen.Tree.SelectedNode!.Item);

        TypeAndEnter(screen, string.Empty, RawInputModifiers.Control);
        Assert.Empty(list.VisibleTexts);
        Assert.Equal("Existing Entity", list.OpenedItem!.Text);
        Assert.Equal([rock, tree], screen.Layer(0).ModelEntityManager.ManagerData.Items);

        screen.Window.Press(PhysicalKey.Escape);
        Assert.Null(list.OpenedItem);
        Assert.Equal("Existing Entity", list.VisibleTexts[list.HighlightedIndex]);
    }

    // The scene goes away while the menu is open. Its group takes the add, and the next one.
    [AvaloniaFact]
    public void Pick_AfterAPeerRemovedTheTarget_AddsAtTheParent()
    {
        var screen = Show();
        var removed = screen.Layer(0);
        OpenAddAt(screen, screen.LayerNode(0));
        using (screen.Provider.GetRequiredService<ChangeOrigins>().Enter(ChangeOrigin.Peer))
            screen.Composition.LayerManager.RemoveItem(removed);
        Settle(screen.Window);

        TypeAndEnter(screen, "blur", RawInputModifiers.Control);
        TypeAndEnter(screen, "mosaic", RawInputModifiers.Control);

        Assert.Empty(removed.TextureModifierManager.ManagerData.Items);
        Assert.Equal([typeof(Mosaic), typeof(Blur), typeof(Layer), typeof(Layer)], screen.Composition.LayerManager.ManagerData.Items.Select(item => item.GetType()));
    }

    // With the whole project gone, the root stack takes the add.
    [AvaloniaTheory]
    [InlineData(RawInputModifiers.None)]
    [InlineData(RawInputModifiers.Control)]
    public void Pick_AfterTheProjectWasCleared_AddsAtTheTopOfTheRoot(RawInputModifiers modifiers)
    {
        var screen = Show();
        var removed = screen.Layer(0);
        var composition = screen.Composition;
        OpenAddAt(screen, screen.LayerNode(0));
        screen.ViewModel.Project.CompositionManager.ClearItems();
        Settle(screen.Window);

        TypeAndEnter(screen, "blur", modifiers);

        Assert.Empty(removed.TextureModifierManager.ManagerData.Items);
        Assert.DoesNotContain(composition.LayerManager.ManagerData.Items, item => item is Blur);
        Assert.IsType<Blur>(Assert.Single(screen.ViewModel.Project.CompositionManager.ManagerData.Items));
    }

    // The removed scene took the modifier. Its group does not, so the pick adds nothing.
    [AvaloniaFact]
    public void Pick_AModifierAfterItsSceneWasRemoved_AddsNothing()
    {
        var screen = Show();
        var removed = screen.Layer(0);
        AddEntityTo(removed, "Sphere");
        Settle(screen.Window);
        var entity = (Entity)removed.ModelEntityManager.ManagerData.Items[0];
        OpenAddAt(screen, screen.LayerNode(0).Children.Single(row => ReferenceEquals(row.Item, entity)));
        screen.Composition.LayerManager.RemoveItem(removed);
        Settle(screen.Window);
        screen.Undo.Clear();

        TypeAndEnter(screen, "grid modifier", RawInputModifiers.Control);

        Assert.Empty(entity.ModifierManager.ManagerData.Items);
        Assert.Equal(0, screen.Undo.StepCount);
        Assert.True(screen.View.MenuAddPanel.IsOpen);
    }

    private static TreeMenus MenusOf(Scene screen) => screen.View.Context.Part<TreeMenus>();

    // On Windows, a key in the open menu goes through its PopupRoot, a top level. The headless platform has none, so the window gets the key.
    private static void PressShift(Scene screen) => RaiseShift(screen.Window, InputElement.KeyDownEvent);

    private static void ReleaseShift(Scene screen) => RaiseShift(screen.Window, InputElement.KeyUpEvent);

    private static void RaiseShift(TopLevel topLevel, RoutedEvent key)
    {
        topLevel.RaiseEvent(new KeyEventArgs { RoutedEvent = key, Key = Key.LeftShift, Source = topLevel });
        Dispatcher.UIThread.RunJobs();
    }

    private static Type[] RowsOf(Scene screen) => screen.Composition.LayerManager.ManagerData.Items.Select(item => item.GetType()).ToArray();

    private static void OpenAddFromThePlus(Scene screen, TreeNode row)
    {
        screen.View.GetVisualDescendants().OfType<ToolbarProjectTree>().Single().IsVisible = true;
        screen.Tree.SelectedNode = row;
        Settle(screen.Window);
        screen.Window.Click(screen.View.GetVisualDescendants().OfType<Button>().First(button => button.Name == "addButton"));
        Settle(screen.Window);
        Assert.True(screen.View.MenuAddPanel.IsOpen);
    }

    // The Shift of Shift+A is still down at the pick. A filter goes into the scene, and with Shift above it.
    [AvaloniaTheory]
    [InlineData(RawInputModifiers.Shift)]
    [InlineData(RawInputModifiers.Shift | RawInputModifiers.Control)]
    public void Shift_HeldSinceTheOpen_KeepsTheDefaultPlace(RawInputModifiers modifiers)
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));

        TypeAndEnter(screen, "blur", modifiers);

        Assert.Equal([typeof(Blur)], FiltersOf(screen.Layer(0)));
        Assert.Equal([typeof(Layer), typeof(Layer), typeof(Layer)], RowsOf(screen));
    }

    [AvaloniaFact]
    public void Shift_PressedAgain_GivesTheOtherPlaceThenTheDefault()
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));
        var menus = MenusOf(screen);
        Assert.False(menus.ShowsOtherPlace);

        for (var time = 0; time < 2; time++)
        {
            ReleaseShift(screen);
            Assert.False(menus.ShowsOtherPlace);
            PressShift(screen);
            Assert.True(menus.ShowsOtherPlace);
        }

        ReleaseShift(screen);
        TypeAndEnter(screen, "blur", RawInputModifiers.None);

        Assert.Equal([typeof(Blur)], FiltersOf(screen.Layer(0)));
        Assert.Equal([typeof(Layer), typeof(Layer), typeof(Layer)], RowsOf(screen));
    }

    // The pick closes the menu before the add, and the add still goes to the other place. It is one undo step.
    [AvaloniaFact]
    public void Shift_AtAnEnter_AddsAtTheOtherPlaceAsOneUndoStep()
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));
        ReleaseShift(screen);
        PressShift(screen);
        screen.Undo.Clear();

        TypeAndEnter(screen, "blur", RawInputModifiers.Shift);

        Assert.False(screen.View.MenuAddPanel.IsOpen);
        Assert.Empty(FiltersOf(screen.Layer(1)));
        Assert.Equal([typeof(Blur), typeof(Layer), typeof(Layer), typeof(Layer)], RowsOf(screen));
        Assert.IsType<Blur>(screen.Tree.SelectedNode!.Item);
        Assert.Equal(1, screen.Undo.StepCount);

        screen.Undo.Undo();
        Assert.Equal([typeof(Layer), typeof(Layer), typeof(Layer)], RowsOf(screen));
    }

    // Mosaic: the target is the new Blur in the group, so its other place is above the group.
    [AvaloniaFact]
    public void Shift_WithControlEnterTwice_AddsBothAtTheOtherPlace()
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));
        ReleaseShift(screen);
        PressShift(screen);
        screen.Undo.Clear();

        TypeAndEnter(screen, "blur", RawInputModifiers.Shift | RawInputModifiers.Control);
        AssertOpenWithAnEmptyField(screen);
        Assert.True(MenusOf(screen).ShowsOtherPlace);
        Assert.Equal([typeof(Blur), typeof(Layer), typeof(Layer), typeof(Layer)], RowsOf(screen));

        TypeAndEnter(screen, "mosaic", RawInputModifiers.Shift | RawInputModifiers.Control);
        AssertOpenWithAnEmptyField(screen);
        Assert.Equal([typeof(Mosaic), typeof(Composition)], screen.ViewModel.Project.CompositionManager.ManagerData.Items.Select(item => item.GetType()));
        Assert.Equal(2, screen.Undo.StepCount);
    }

    [AvaloniaTheory]
    [InlineData(RawInputModifiers.Shift, false)]
    [InlineData(RawInputModifiers.Shift | RawInputModifiers.Control, true)]
    public void Shift_AtAClick_AddsAtTheOtherPlace(RawInputModifiers modifiers, bool isOpenAfter)
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));
        ReleaseShift(screen);
        PressShift(screen);
        SearchBoxOf(screen).Text = "blur";
        Settle(screen.Window);
        var at = screen.Window.CenterOf(screen.View.MenuAddPanel.List.EntryVisuals[0]);

        screen.Window.MouseMove(at, modifiers);
        screen.Window.MouseDown(at, MouseButton.Left, modifiers);
        screen.Window.MouseUp(at, MouseButton.Left, modifiers);
        Settle(screen.Window);

        Assert.Equal(isOpenAfter, screen.View.MenuAddPanel.IsOpen);
        Assert.Equal([typeof(Blur), typeof(Layer), typeof(Layer), typeof(Layer)], RowsOf(screen));
    }

    // A modifier has only the place in the selected row.
    [AvaloniaFact]
    public void Shift_AnEntryWithOnePlace_KeepsThatPlace()
    {
        var screen = Show();
        var entity = AddEntityTo(screen.Layer(0), "Sphere");
        Settle(screen.Window);
        OpenAddAt(screen, screen.LayerNode(0).Children.Single(row => ReferenceEquals(row.Item, entity)));
        ReleaseShift(screen);
        PressShift(screen);

        TypeAndEnter(screen, "grid modifier", RawInputModifiers.Shift);

        Assert.Single(entity.ModifierManager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Shift_AnExistingItem_GoesToTheNearestScene()
    {
        var screen = Show();
        var rock = AddEntityTo(screen.Layer(1), "Rock");
        Settle(screen.Window);
        OpenAddAt(screen, screen.LayerNode(0));
        ReleaseShift(screen);
        TypeAndEnter(screen, "existing entity", RawInputModifiers.None);
        PressShift(screen);

        TypeAndEnter(screen, "rock", RawInputModifiers.Shift);

        Assert.Same(rock, Assert.Single(screen.Layer(0).ModelEntityManager.ManagerData.Items));
    }

    [AvaloniaFact]
    public void Shift_AfterTheOpenFromThePlus_CountsAtOnce()
    {
        var screen = Show();
        OpenAddFromThePlus(screen, screen.LayerNode(0));
        Assert.False(MenusOf(screen).ShowsOtherPlace);

        PressShift(screen);

        Assert.True(MenusOf(screen).ShowsOtherPlace);
    }

    [AvaloniaFact]
    public void Shift_InThePopupRootOfTheMenu_GivesTheOtherPlaceThenTheDefault()
    {
        var screen = Show();
        OpenAddFromThePlus(screen, screen.LayerNode(0));
        using var root = TestPopupRoot.Of(screen.Window);

        RaiseShift(root, InputElement.KeyDownEvent);
        Assert.True(MenusOf(screen).ShowsOtherPlace);

        RaiseShift(root, InputElement.KeyUpEvent);
        Assert.False(MenusOf(screen).ShowsOtherPlace);
    }

    // The window gets no key up of a Shift that goes up in another window.
    [AvaloniaFact]
    public void Shift_ReleasedInAnotherWindow_GivesTheDefaultPlaceAtTheNextOpen()
    {
        var screen = Show();
        CallPlatform(screen.Window, "Activated");

        for (var time = 1; time <= 2; time++)
        {
            OpenAddFromThePlus(screen, screen.LayerNode(0));
            PressShift(screen);
            Assert.True(MenusOf(screen).ShowsOtherPlace);

            CallPlatform(screen.Window, "Deactivated");
            Settle(screen.Window);
            Assert.False(screen.View.MenuAddPanel.IsOpen);

            CallPlatform(screen.Window, "Activated");
            OpenAddAt(screen, screen.LayerNode(0));
            TypeAndEnter(screen, "blur", RawInputModifiers.None);

            Assert.False(MenusOf(screen).ShowsOtherPlace);
            Assert.Equal(time, FiltersOf(screen.Layer(0)).Length);
        }

        Assert.Equal([typeof(Layer), typeof(Layer), typeof(Layer)], RowsOf(screen));
    }

    // Calls what Windows calls when a window gets or loses the focus. The callbacks are internal to Avalonia.
    private static void CallPlatform(Window window, string callback)
    {
        ((Action)typeof(IWindowBaseImpl).GetProperty(callback)!.GetValue(window.PlatformImpl)!)();
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Shift_WithALetter_TypesTheCapitalLetter()
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));
        ReleaseShift(screen);
        PressShift(screen);

        screen.Window.KeyPressQwerty(PhysicalKey.B, RawInputModifiers.Shift);
        screen.Window.KeyTextInput("B");
        screen.Window.KeyReleaseQwerty(PhysicalKey.B, RawInputModifiers.Shift);
        Assert.Equal("B", SearchBoxOf(screen).Text);
        Assert.True(MenusOf(screen).ShowsOtherPlace);

        ReleaseShift(screen);
        Assert.False(MenusOf(screen).ShowsOtherPlace);
    }

    [AvaloniaFact]
    public void ShownPlaceChanged_ShiftTheHighlightAndTheClose_RaiseIt()
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));
        ReleaseShift(screen);
        var changes = 0;
        MenusOf(screen).ShownPlaceChanged += (_, _) => changes++;

        PressShift(screen);
        Assert.Equal(1, changes);

        ReleaseShift(screen);
        Assert.Equal(2, changes);

        screen.Window.Press(PhysicalKey.ArrowDown);
        Assert.Equal(3, changes);

        screen.View.MenuAddPanel.Close();
        Settle(screen.Window);
        Assert.Equal(4, changes);

        PressShift(screen);
        Assert.Equal(4, changes);
    }

    private static void ControlZ(Scene screen)
    {
        screen.Window.Press(PhysicalKey.Z, RawInputModifiers.Control);
        Settle(screen.Window);
    }

    private static TreeNode RowOf(Scene screen, object item) =>
        TreeWalk.FindNode(screen.Tree.Roots, row => ReferenceEquals(row.Item, item))!;

    [AvaloniaFact]
    public void ControlZ_AfterTwoAdds_TakesThemBackOneByOne()
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));
        TypeAndEnter(screen, "blur", RawInputModifiers.Control);
        TypeAndEnter(screen, "mosaic", RawInputModifiers.Control);
        var blur = screen.Layer(0).TextureModifierManager.ManagerData.Items[0];

        ControlZ(screen);
        Assert.Equal([typeof(Blur)], FiltersOf(screen.Layer(0)));
        Assert.Same(blur, screen.Tree.SelectedNode!.Item);
        AssertOpenWithAnEmptyField(screen);

        ControlZ(screen);
        Assert.Empty(FiltersOf(screen.Layer(0)));
        Assert.Same(screen.LayerNode(0), screen.Tree.SelectedNode);
        Assert.Same(screen.LayerNode(0), screen.Tree.CursorNode);
        AssertOpenWithAnEmptyField(screen);
        Assert.True(screen.View.Entries.Surfaces.AddLine.IsVisible);

        TypeAndEnter(screen, "ascii", RawInputModifiers.Control);
        Assert.Equal([typeof(Ascii)], FiltersOf(screen.Layer(0)));
    }

    [AvaloniaFact]
    public void TakeBackAdd_TwoAdds_ShowsTheTarget()
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));
        TypeAndEnter(screen, "blur", RawInputModifiers.Control);
        TypeAndEnter(screen, "mosaic", RawInputModifiers.Control);
        var blur = RowOf(screen, screen.Layer(0).TextureModifierManager.ManagerData.Items[0]);

        ControlZ(screen);
        Assert.Same(blur, screen.Tree.InspectedNode);

        ControlZ(screen);
        Assert.Same(screen.LayerNode(0), screen.Tree.InspectedNode);
    }

    [AvaloniaFact]
    public void TakeBackAdd_AnAddOfAHiddenRow_KeepsTheInspector()
    {
        var screen = Show();
        var shown = screen.LayerNode(1);
        screen.Tree.Inspect(shown);
        OpenAddAt(screen, screen.LayerNode(0));
        TypeAndEnter(screen, "alpha modifier", RawInputModifiers.Control);

        ControlZ(screen);

        Assert.Empty(screen.Layer(0).ModifierManager.ManagerData.Items);
        Assert.Same(shown, screen.Tree.InspectedNode);
    }

    [AvaloniaFact]
    public void ControlZ_AThirdTime_ChangesNothing()
    {
        var screen = Show();
        screen.Layer(0).TextureModifierManager.AddItem(typeof(Ascii));
        Settle(screen.Window);
        OpenAddAt(screen, screen.LayerNode(0));
        var steps = screen.Undo.StepCount;
        TypeAndEnter(screen, "blur", RawInputModifiers.Control);
        TypeAndEnter(screen, "mosaic", RawInputModifiers.Control);

        for (var i = 0; i < 4; i++)
            ControlZ(screen);

        Assert.Equal([typeof(Ascii)], FiltersOf(screen.Layer(0)));
        Assert.Equal(steps, screen.Undo.StepCount);
        AssertOpenWithAnEmptyField(screen);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ControlZ_AfterAnAddInAGroup_SelectsTheGroupAgain(bool isFull)
    {
        var screen = Show();
        if (!isFull)
            screen.Composition.LayerManager.ClearItems();
        Settle(screen.Window);
        var rows = RowsOf(screen);
        OpenAddAt(screen, screen.CompositionNode);

        for (var time = 0; time < 2; time++)
        {
            TypeAndEnter(screen, "mosaic", RawInputModifiers.Control);
            Assert.Equal(rows.Length + 1, RowsOf(screen).Length);

            ControlZ(screen);
            Assert.Equal(rows, RowsOf(screen));
            Assert.Same(screen.CompositionNode, screen.Tree.SelectedNode);
        }
    }

    [AvaloniaFact]
    public void ControlZ_AfterAnAddAtTheRoot_SelectsNoRow()
    {
        var screen = Show();
        OpenAddAt(screen, null);
        Assert.Null(screen.Tree.TargetNode);
        TypeAndEnter(screen, "mosaic", RawInputModifiers.Control);
        Assert.NotNull(screen.Tree.SelectedNode);

        ControlZ(screen);

        Assert.IsType<Composition>(Assert.Single(screen.ViewModel.Project.CompositionManager.ManagerData.Items));
        Assert.Null(screen.Tree.SelectedNode);
        Assert.Null(screen.Tree.TargetNode);
        AssertOpenWithAnEmptyField(screen);
    }

    // The cursor row is the target, and its list has another selected item. Its selection after the undo is no undo step.
    [AvaloniaFact]
    public void ControlZ_WithATargetThatWasNotSelected_AddsNoUndoStep()
    {
        var screen = Show();
        var filters = screen.Layer(0).TextureModifierManager;
        filters.AddItem(typeof(Ascii));
        filters.AddItem(typeof(Blur));
        Settle(screen.Window);
        screen.Tree.SelectedNode = RowOf(screen, filters.ManagerData.Items[0]);
        var target = RowOf(screen, filters.ManagerData.Items[1]);
        screen.Tree.CursorNode = target;
        PointOnTree(screen);
        PressShiftA(screen);
        Settle(screen.Window);
        var steps = screen.Undo.StepCount;
        for (var time = 0; time < 2; time++)
        {
            TypeAndEnter(screen, "mosaic", RawInputModifiers.Control);
            Assert.Contains(typeof(Mosaic), FiltersOf(screen.Layer(0)));

            ControlZ(screen);
            Assert.DoesNotContain(typeof(Mosaic), FiltersOf(screen.Layer(0)));
            Assert.Same(target, screen.Tree.SelectedNode);
            Assert.Same(target, screen.Tree.CursorNode);
            Assert.Equal(steps, screen.Undo.StepCount);
            Assert.Equal(1, screen.Undo.RedoStepCount);
        }
    }

    [AvaloniaFact]
    public void ControlZ_AfterATypedAndClearedText_TakesBackTheAdd()
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));
        TypeAndEnter(screen, "blur", RawInputModifiers.Control);
        screen.Window.KeyTextInput("m");
        screen.Window.Press(PhysicalKey.Backspace);
        Settle(screen.Window);

        ControlZ(screen);

        Assert.Empty(FiltersOf(screen.Layer(0)));
        AssertOpenWithAnEmptyField(screen);
    }

    [AvaloniaFact]
    public void ControlZ_WithText_KeepsTheProject()
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));
        TypeAndEnter(screen, "blur", RawInputModifiers.Control);
        var steps = screen.Undo.StepCount;
        screen.Window.KeyTextInput("mos");
        Settle(screen.Window);

        ControlZ(screen);

        Assert.Equal([typeof(Blur)], FiltersOf(screen.Layer(0)));
        Assert.Equal(steps, screen.Undo.StepCount);
        Assert.NotEqual("mos", SearchBoxOf(screen).Text);
    }

    // Other work after the add keeps the count the same at the limit of the history, and after an undo.
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void ControlZ_AfterAnotherUndoStep_ChangesNothing(bool isAtTheLimit)
    {
        var screen = Show();
        if (isAtTheLimit)
        {
            for (var i = 0; i < UndoManager.MaxSteps; i++)
                screen.Layer(1).TextureModifierManager.AddItem(typeof(Ascii));
            Settle(screen.Window);
        }

        OpenAddAt(screen, screen.LayerNode(0));
        TypeAndEnter(screen, "blur", RawInputModifiers.Control);
        var steps = screen.Undo.StepCount;
        if (!isAtTheLimit)
            screen.Undo.Undo();
        screen.Layer(2).TextureModifierManager.AddItem(typeof(Ascii));
        Settle(screen.Window);
        Assert.Equal(steps, screen.Undo.StepCount);

        ControlZ(screen);
        ControlZ(screen);

        Assert.Equal([typeof(Ascii)], FiltersOf(screen.Layer(2)));
        Assert.Equal(isAtTheLimit ? [typeof(Blur)] : [], FiltersOf(screen.Layer(0)));
        Assert.Equal(steps, screen.Undo.StepCount);
    }

    [AvaloniaFact]
    public void ControlZ_AfterAnAddThatAToggleHides_TakesItBack()
    {
        var screen = Show();
        var entity = AddEntityTo(screen.Layer(0), "Sphere");
        Settle(screen.Window);
        OpenAddAt(screen, RowOf(screen, entity));
        TypeAndEnter(screen, "grid modifier", RawInputModifiers.Control);
        Assert.Single(entity.ModifierManager.ManagerData.Items);

        ControlZ(screen);

        Assert.Empty(entity.ModifierManager.ManagerData.Items);
        Assert.Same(entity, screen.Tree.SelectedNode!.Item);
        AssertOpenWithAnEmptyField(screen);
    }

    [AvaloniaFact]
    public void ControlZ_InTheSubList_BringsTheItemBackIntoTheSubList()
    {
        var screen = Show();
        AddEntityTo(screen.Layer(1), "Rock");
        AddEntityTo(screen.Layer(1), "Tree");
        Settle(screen.Window);
        OpenAddAt(screen, screen.LayerNode(0));
        TypeAndEnter(screen, "existing entity", RawInputModifiers.None);
        TypeAndEnter(screen, "rock", RawInputModifiers.Control);
        var list = screen.View.MenuAddPanel.List;
        Assert.Equal(["Tree"], list.VisibleTexts);

        ControlZ(screen);

        Assert.Equal("Existing Entity", list.OpenedItem!.Text);
        Assert.Equal(["Rock", "Tree"], list.VisibleTexts);
        Assert.Empty(screen.Layer(0).ModelEntityManager.ManagerData.Items);
        Assert.Same(screen.LayerNode(0), screen.Tree.SelectedNode);
        AssertOpenWithAnEmptyField(screen);
    }

    // The peer removes the scene that was the target. The add is above it, so its step can still go back.
    [AvaloniaFact]
    public void ControlZ_AfterAPeerRemovedTheTarget_SelectsTheParent()
    {
        var screen = Show();
        var removed = screen.Layer(0);
        OpenAddAt(screen, screen.LayerNode(0));
        TypeAndEnter(screen, "group", RawInputModifiers.Control);
        Assert.IsType<Composition>(screen.Composition.LayerManager.ManagerData.Items[0]);
        using (screen.Provider.GetRequiredService<ChangeOrigins>().Enter(ChangeOrigin.Peer))
            screen.Composition.LayerManager.RemoveItem(removed);
        Settle(screen.Window);

        ControlZ(screen);

        Assert.Equal([typeof(Layer), typeof(Layer)], RowsOf(screen));
        Assert.Same(screen.CompositionNode, screen.Tree.SelectedNode);
    }

    [AvaloniaFact]
    public void ControlZ_InTheNextMenu_KeepsTheAddsOfTheMenuBefore()
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));
        TypeAndEnter(screen, "blur", RawInputModifiers.Control);
        screen.View.MenuAddPanel.Close();
        Settle(screen.Window);
        OpenAddAt(screen, screen.LayerNode(0));

        ControlZ(screen);

        Assert.Equal([typeof(Blur)], FiltersOf(screen.Layer(0)));
        AssertOpenWithAnEmptyField(screen);
    }

    [AvaloniaFact]
    public void ControlZ_WithAnotherShortcutOfUndo_ChangesNothingAndTheShortcutTakesBack()
    {
        var screen = Show();
        screen.Tree.Shortcuts.Set(ShortcutCommands.EditUndo, new KeyGesture(Key.U, KeyModifiers.Control));
        OpenAddAt(screen, screen.LayerNode(0));
        TypeAndEnter(screen, "blur", RawInputModifiers.Control);

        ControlZ(screen);
        Assert.Equal([typeof(Blur)], FiltersOf(screen.Layer(0)));

        SearchBoxOf(screen).Text = "";
        Settle(screen.Window);
        screen.Window.Press(PhysicalKey.U, RawInputModifiers.Control);
        Settle(screen.Window);
        Assert.Empty(FiltersOf(screen.Layer(0)));
    }

    // The menu of the + has no search field.
    [AvaloniaFact]
    public void ControlZ_InTheMenuOfThePlus_TakesBackOnlyItsAdds()
    {
        var screen = Show();
        screen.Layer(0).TextureModifierManager.AddItem(typeof(Ascii));
        Settle(screen.Window);
        OpenAddFromThePlus(screen, screen.LayerNode(0));
        var rows = RowsOf(screen).Length;
        screen.Window.Press(PhysicalKey.Enter, RawInputModifiers.Control);
        Settle(screen.Window);
        Assert.Equal(rows + 1, RowsOf(screen).Length);

        ControlZ(screen);
        ControlZ(screen);

        Assert.Equal(rows, RowsOf(screen).Length);
        Assert.Equal([typeof(Ascii)], FiltersOf(screen.Layer(0)));
        Assert.True(screen.View.MenuAddPanel.IsOpen);
    }

    [AvaloniaFact]
    public void Redo_InTheOpenMenu_KeepsTheProject()
    {
        var screen = Show();
        OpenAddAt(screen, screen.LayerNode(0));
        TypeAndEnter(screen, "blur", RawInputModifiers.Control);
        ControlZ(screen);
        Assert.Equal(1, screen.Undo.RedoStepCount);

        screen.Window.Press(PhysicalKey.Y, RawInputModifiers.Control);
        screen.Window.Press(PhysicalKey.Z, RawInputModifiers.Control | RawInputModifiers.Shift);
        Settle(screen.Window);

        Assert.Equal(1, screen.Undo.RedoStepCount);
        Assert.Empty(FiltersOf(screen.Layer(0)));
    }

    // On Windows the menu is in a PopupRoot. The keys of the window do not run from it.
    [AvaloniaFact]
    public void KeyInAPopupRoot_OfUndoAndRedo_DoesNotReachTheKeysOfTheWindow()
    {
        var screen = Show();
        screen.Layer(0).TextureModifierManager.AddItem(typeof(Ascii));
        screen.Layer(0).TextureModifierManager.AddItem(typeof(Blur));
        screen.Undo.Undo();
        Settle(screen.Window);
        var (undo, redo) = (screen.Undo.StepCount, screen.Undo.RedoStepCount);
        using var root = TestPopupRoot.Of(screen.Window);
        var button = new Button { Content = "Focus" };
        root.Content = button;
        root.Show();
        Dispatcher.UIThread.RunJobs();
        button.Focus();
        Assert.True(button.IsFocused);

        root.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
        root.KeyPressQwerty(PhysicalKey.Y, RawInputModifiers.Control);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal((undo, redo), (screen.Undo.StepCount, screen.Undo.RedoStepCount));
    }

    private static void SearchTree(Scene screen, string text)
    {
        screen.Tree.SearchText = text;
        Settle(screen.Window);
    }

    private static void AssertRowInView(Scene screen, TreeNode row)
    {
        var entry = screen.View.Entries.EntryOf(row);
        Assert.NotNull(entry);
        var top = entry.TranslatePoint(default, screen.View.Scroller)!.Value.Y;
        Assert.InRange(top, -0.01, screen.View.Scroller.Viewport.Height - entry.Bounds.Height + 0.01);
    }

    // The tree is long, so the new row needs a scroll after the search ends.
    [AvaloniaTheory]
    [InlineData(RawInputModifiers.None)]
    [InlineData(RawInputModifiers.Control)]
    public void Add_AnItemThatTheSearchHides_ClearsTheSearch(RawInputModifiers modifiers)
    {
        var screen = Show();
        for (var i = 0; i < 40; i++)
            screen.Composition.LayerManager.AddItem(typeof(Layer));
        var scene = (Layer)screen.Composition.LayerManager.ManagerData.Items[^1];
        scene.TextureModifierManager.AddItem(typeof(Blur));
        Settle(screen.Window);
        SearchTree(screen, "blur");
        OpenAddAt(screen, RowOf(screen, scene.TextureModifierManager.ManagerData.Items[0]));

        TypeAndEnter(screen, "mosaic", modifiers);

        Assert.Equal("", screen.Tree.SearchText);
        Assert.False(screen.Tree.IsSearchActive);
        var row = screen.Tree.SelectedNode!;
        Assert.IsType<Mosaic>(row.Item);
        Assert.Same(row, screen.Tree.CursorNode);
        AssertRowInView(screen, row);
        if (modifiers == RawInputModifiers.Control)
            AssertOpenWithAnEmptyField(screen);
    }

    // The first match is above the new row. The cursor goes to the new row.
    [AvaloniaTheory]
    [InlineData(RawInputModifiers.None)]
    [InlineData(RawInputModifiers.Control)]
    public void Add_AnItemThatMatchesTheSearch_KeepsTheSearch(RawInputModifiers modifiers)
    {
        var screen = Show();
        screen.Layer(0).TextureModifierManager.AddItem(typeof(Blur));
        screen.Layer(1).TextureModifierManager.AddItem(typeof(Blur));
        Settle(screen.Window);
        SearchTree(screen, "blur");
        OpenAddAt(screen, RowOf(screen, screen.Layer(1).TextureModifierManager.ManagerData.Items[0]));

        TypeAndEnter(screen, "blur glow", modifiers);

        Assert.Equal("blur", screen.Tree.SearchText);
        var row = screen.Tree.SelectedNode!;
        Assert.IsType<BlurGlow>(row.Item);
        Assert.Same(row, screen.Tree.CursorNode);
        AssertRowInView(screen, row);
        if (modifiers == RawInputModifiers.Control)
            AssertOpenWithAnEmptyField(screen);
    }

    // The new scene does not match, but the content in it does, so the tree shows both.
    [AvaloniaTheory]
    [InlineData("camera", "camera")]
    [InlineData("blur", "")]
    public void Add_ACameraInANewScene_FollowsTheMatchOfTheCamera(string search, string expected)
    {
        var screen = Show();
        screen.Layer(0).CameraManager.AddItem(typeof(Camera));
        Settle(screen.Window);
        SearchTree(screen, search);
        OpenAddAt(screen, screen.CompositionNode);

        TypeAndEnter(screen, "camera", RawInputModifiers.Control);

        var row = screen.Tree.SelectedNode!;
        Assert.IsType<Camera>(row.Item);
        Assert.IsType<Layer>(row.Parent!.Item);
        Assert.Same(row, screen.Tree.CursorNode);
        Assert.Equal(expected, screen.Tree.SearchText);
        AssertRowInView(screen, row);
    }

    [AvaloniaFact]
    public void Add_AnItemThatAToggleHides_KeepsTheToggleAndClearsTheSearch()
    {
        var screen = Show();
        var entity = AddEntityTo(screen.Layer(0), "Sphere");
        Settle(screen.Window);
        SearchTree(screen, "sphere");
        OpenAddAt(screen, RowOf(screen, entity));
        var settings = screen.View.Entries.ViewSettings!;
        Assert.False(settings.ShowsModifiers);

        TypeAndEnter(screen, "grid modifier", RawInputModifiers.Control);

        Assert.Single(entity.ModifierManager.ManagerData.Items);
        Assert.False(settings.ShowsModifiers);
        Assert.Equal("", screen.Tree.SearchText);
        Assert.Same(entity, screen.Tree.CursorNode!.Item);
        AssertOpenWithAnEmptyField(screen);
    }

    [AvaloniaFact]
    public void ControlZ_AfterAnAddThatClearedTheSearch_KeepsTheSearchEmpty()
    {
        var screen = Show();
        screen.Layer(0).TextureModifierManager.AddItem(typeof(Blur));
        Settle(screen.Window);
        SearchTree(screen, "blur");
        var blur = RowOf(screen, screen.Layer(0).TextureModifierManager.ManagerData.Items[0]);
        OpenAddAt(screen, blur);
        TypeAndEnter(screen, "mosaic", RawInputModifiers.Control);

        ControlZ(screen);

        Assert.Equal([typeof(Blur)], FiltersOf(screen.Layer(0)));
        Assert.Equal("", screen.Tree.SearchText);
        Assert.Same(blur, screen.Tree.SelectedNode);
        AssertOpenWithAnEmptyField(screen);
    }

    // An add of another part of the application keeps the search.
    [AvaloniaFact]
    public void AddItem_OutsideTheMenu_KeepsTheSearch()
    {
        var screen = Show();
        screen.Layer(0).TextureModifierManager.AddItem(typeof(Blur));
        Settle(screen.Window);
        SearchTree(screen, "blur");

        screen.Layer(0).TextureModifierManager.AddItem(typeof(Mosaic));
        Settle(screen.Window);

        Assert.Equal("blur", screen.Tree.SearchText);
    }
}
