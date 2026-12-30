// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.Studio.Avalonia.Views.Tree.Input.Drag;
using CMiX.Studio.Avalonia.Views.Tree.Input.Scroll;
using CMiX.UI.KeyHints;
using CMiX.UI.Language;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Placement;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Views.Tree.Input;

// The menus of the tree: a right click, the Menu key, W and Shift+A.
internal sealed class TreeMenus : TreeBehavior
{
    private ProjectTree? tree;

    // The entry of the context menu. The menu of the project has none.
    private TreeNode? menuNode;

    // The open Add menu: its tree, and the row that its places come from. No row is the root stack.
    private ProjectTree? addTree;
    private TreeNode? addTarget;

    // The adds of the open Add menu, the last one on top.
    private readonly Stack<TreeAddStep> addSteps = [];

    // The undo key of the open Add menu. With a text in the search field, the key is the undo of the text.
    private readonly KeyBinding takeBackKey;

    public TreeMenus()
    {
        takeBackKey = new KeyBinding { Command = new RelayCommand(TakeBackAdd, () => !PanelAdd.HasSearchText) };
    }

    // The window of the open Add menu. Its held modifiers give Shift.
    private TopLevel? addWindow;

    // The Shift that opens the menu does not count. Shift counts after it is up once.
    private bool isShiftReady;

    // True while the Add menu adds at the other place. A pick that closes the menu adds later, so the value stays after the close.
    internal bool ShowsOtherPlace { get; private set; }

    internal bool IsAddOpen => addWindow is not null;

    // Shift, the highlight or the open state of the Add menu changed.
    internal event EventHandler? ShownPlaceChanged;

    private Control Host => Context.Scroller;

    private PanelAdd PanelAdd => Context.PanelAdd;

    private TreeEntryReveal Reveal => Part<TreeEntryReveal>();

    protected override void OnWatch(ProjectTree attached)
    {
        tree = attached;
        Host.AddHandler(Control.ContextRequestedEvent, OnContextRequested, RoutingStrategies.Bubble);
        Context.Entries.Rebuilt += OnEntriesRebuilt;
    }

    // A set menu adds its own handler, so the menu goes too, and the handler of the next watch runs first.
    protected override void OnUnwatch()
    {
        var host = Host;
        Context.Entries.Rebuilt -= OnEntriesRebuilt;
        host.RemoveHandler(Control.ContextRequestedEvent, OnContextRequested);
        host.ContextMenu?.Close();
        host.ContextMenu = null;
        menuNode = null;
        StopFollowingAdd();
        addSteps.Clear();
        tree = null;
    }

    // The panel puts its anchor entry on the point: the search field.
    public void OpenAddAtTarget(ProjectTree target)
    {
        EntryTree? entry = null;
        if (target.TargetNode is { } node)
            entry = Reveal.ShownEntryOf(node);

        var anchor = PopupAnchor.Point(ShortcutPoint(entry), null, Host);
        OpenAdd(target, PopupPlace.UnderCursor, anchor, new PanelAddOptions(PanelAdd.Title));
    }

    public void OpenAddUnderButton(ProjectTree target, PopupAnchor button) =>
        OpenAdd(target, PopupPlace.UnderButton, button, new PanelAddOptions(PanelAdd.Title) { ShowsSearch = false });

    private void OpenAdd(ProjectTree target, PopupPlace place, PopupAnchor anchor, PanelAddOptions options)
    {
        addTree = target;
        addTarget = target.TargetNode;
        PanelAdd.Open(place, anchor, target.GetAddGroups(addTarget), options with { StaysOpenWithControl = true, Add = AddItem });
        StopFollowingAdd();
        if (PanelAdd.IsOpen)
            FollowAdd();
    }

    private void FollowAdd()
    {
        isShiftReady = false;
        addSteps.Clear();
        if (addTree!.Shortcuts[ShortcutCommands.EditUndo] is { } undo)
        {
            takeBackKey.Gesture = undo;
            PanelAdd.KeyBindings.Add(takeBackKey);
        }

        addWindow = TopLevel.GetTopLevel(Host);
        addWindow!.PropertyChanged += OnAddWindowChanged;
        PanelAdd.HighlightChanged += OnAddHighlightChanged;
        PanelAdd.Closed += OnAddClosed;
        ReadShift();
    }

    private void StopFollowingAdd()
    {
        if (addWindow is null)
            return;

        addWindow.PropertyChanged -= OnAddWindowChanged;
        PanelAdd.HighlightChanged -= OnAddHighlightChanged;
        PanelAdd.Closed -= OnAddClosed;
        PanelAdd.KeyBindings.Remove(takeBackKey);
        addWindow = null;
    }

    private void OnAddWindowChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == KeyHintPointer.HeldModifiersProperty)
            ReadShift();
    }

    private void OnAddHighlightChanged(object? sender, EventArgs e) => ShownPlaceChanged?.Invoke(this, EventArgs.Empty);

    private void OnAddClosed(object? sender, EventArgs e)
    {
        StopFollowingAdd();
        ShownPlaceChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ReadShift()
    {
        var isDown = KeyHintPointer.GetHeldModifiers(addWindow!).HasFlag(KeyModifiers.Shift);
        if (!isDown)
            isShiftReady = true;

        ShowsOtherPlace = isDown && isShiftReady;
        ShownPlaceChanged?.Invoke(this, EventArgs.Empty);
    }

    // The line of the highlighted entry in the rows of now. Null when no entry with a place is highlighted or the menu is closed.
    internal TreeAddLine? ShownAddLine()
    {
        if (!IsAddOpen || tree is not { } active || !ReferenceEquals(active, addTree) || PanelAdd.HighlightedAdd is not { Category: { } category } add)
            return null;

        var target = addTarget is null ? null : TreeWalk.NearestInTree(addTarget);
        var places = active.PlacesOf(add, target);
        return PlaceOf(places) is { } place ? TreeAddLine.Of(place, category) : null;
    }

    private TreeAddPlace? PlaceOf(TreeAddPlaces places) => ShowsOtherPlace ? places.Other : places.Default;

    // Every add of the Add menu. The places are read again here, because a peer can remove the target while the menu is open:
    // then the nearest parent that is still in the tree takes the add. An open menu shows the places from the new row.
    private void AddItem(TreeAdd picked)
    {
        if (tree is not { } active || !ReferenceEquals(active, addTree))
            return;

        if (addTarget is not null)
            addTarget = TreeWalk.NearestInTree(addTarget);

        var add = active.GetAddGroups(addTarget).SelectMany(group => group.Leaves).FirstOrDefault(add => add.Id == picked.Id);
        var target = addTarget;
        var stepBefore = active.LastStep;
        if (add is not null && PlaceOf(add.Places) is { } place && active.AddItemAndSelect(add, place, Context.Entries.IsHiddenByToggle) is { } row)
            addTarget = row;

        if (active.LastStep is { } step && !ReferenceEquals(step, stepBefore))
            addSteps.Push(new TreeAddStep(step, target));

        if (PanelAdd.IsOpen)
            PanelAdd.ShowGroups(active.GetAddGroups(addTarget));
    }

    // Takes back only the adds of the open menu, and only while the last one is the last undo step. It never undoes other work.
    private void TakeBackAdd()
    {
        if (tree is not { } active || !ReferenceEquals(active, addTree) || !addSteps.TryPeek(out var last) || !active.TakeBackAdd(last))
            return;

        addSteps.Pop();
        addTarget = active.TargetNode;
        PanelAdd.ShowGroups(active.GetAddGroups(addTarget));
    }

    // A target entry that is not shown opens no menu.
    public void OpenMenuAtTarget(ProjectTree target)
    {
        if (target.TargetNode is not { } node)
            OpenMenu(null, ShortcutPoint(null));
        else if (Reveal.ShownEntryOf(node) is { } entry)
            OpenMenu(entry, ShortcutPoint(entry));
    }

    // A shortcut opens at the pointer while the pointer is over the tree, else on the target entry.
    private Point ShortcutPoint(EntryTree? targetEntry)
    {
        var pointer = Part<TreeLastPointer>();
        if (pointer.IsOverTree)
            return CursorPoint.OfPointer(pointer.Last, Host);

        return PointWithoutPointer(targetEntry);
    }

    // A menu set during the event does not open on that event, so it opens here. The entries of the menu act on the selection, so a right click selects first.
    private void OnContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if (Part<TreeGrab>().IsGrabbing)
        {
            e.Handled = true;
            return;
        }

        if (e.TryGetPosition(Host, out _))
        {
            if (EntryTree.Of(e.Source)?.DataContext is TreeNode node && tree is not null)
                tree.SelectByRightClick(node);

            if (OpenMenu(EntryTree.Of(e.Source), CursorPoint.Of(e, Host, null)))
                e.Handled = true;
            return;
        }

        var entry = EntryTree.Of(e.Source) ?? (tree?.TargetNode is { } target ? Reveal.ShownEntryOf(target) : null);
        if (OpenMenu(entry, PointWithoutPointer(entry)))
            e.Handled = true;
    }

    // No entry opens the menu of the project.
    private bool OpenMenu(EntryTree? entry, Point point)
    {
        if (PrepareMenu(entry) is not { } menu)
            return false;

        ContextMenuTitled.OpenUnderCursor(menu, Host, point);
        return true;
    }

    // A key opens the menu on the middle of the entry, else on the focused control.
    private Point PointWithoutPointer(EntryTree? entry)
    {
        if (entry is not null && TopLevel.GetTopLevel(Host) is { } window && TreeEntryAnchor.CenterOf(entry, window) is { } middle)
            return middle;

        return CursorPoint.OfFocus(Host, null);
    }

    private ContextMenu? PrepareMenu(EntryTree? entry)
    {
        Host.ContextMenu?.Close();

        var menu = entry?.DataContext is TreeNode node && tree is not null ? CreateMenu(entry, node, tree)
            : entry is null && tree is not null ? CreateSpaceMenu(tree)
            : null;
        Host.ContextMenu = menu;
        menuNode = entry?.DataContext as TreeNode;
        if (menu is null)
            return null;

        menu.Opened += OnMenuOpenedOrClosed;
        menu.Closed += OnMenuOpenedOrClosed;
        return menu;
    }

    // The entries of the menu act on its item, so the menu closes when the item leaves the project.
    private void OnEntriesRebuilt(object? sender, EventArgs e)
    {
        if (menuNode is { } node && Host.ContextMenu is { IsOpen: true } menu && !TreeWalk.IsInTree(node))
            menu.Close();
    }

    private void OnMenuOpenedOrClosed(object? sender, RoutedEventArgs e) => Part<TreeHints>().Update();

    private ContextMenu CreateSpaceMenu(ProjectTree project) =>
        ContextMenuPrefab.Create(Host, EntryMenuKind.Group, () => null, () => UiText.Of("Project"),
            gestureOf: command => project.Shortcuts[command], groupItems: null, duplicateItem: null);

    private ContextMenu CreateMenu(EntryTree entry, TreeNode node, ProjectTree project) =>
        ContextMenuPrefab.Create(
            entry,
            TreeMenuKind.Of(node),
            () => TargetPlace.Reached(node.Owner, node.Item),
            () => node.ShownName,
            gestureOf: command => project.Shortcuts[command],
            groupItems: project.GroupItemsCommand,
            duplicateItem: project.DuplicateItemCommand);
}
