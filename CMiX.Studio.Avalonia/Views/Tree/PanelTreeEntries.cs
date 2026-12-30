// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Views.Tree;

// The entries of the tree, each one a direct child, placed by TreeLayout. Only the entries near the view of the scroller have a control.
public sealed partial class PanelTreeEntries : Panel
{
    private readonly TreeNodeWatch watch = new();
    private readonly TreeSurfaces surfaces;
    private readonly TreeEntryControls entryControls;
    private readonly TreeShownLayout shown;
    private readonly TreeRebuildQueue rebuildQueue;

    private bool isAttached;
    private ScrollViewer? scroller;

    static PanelTreeEntries()
    {
        AffectsParentArrange<PanelTreeEntries>(TopProperty);
    }

    public PanelTreeEntries()
    {
        surfaces = new TreeSurfaces(this);
        entryControls = new TreeEntryControls(this, surfaces);
        shown = new TreeShownLayout(entryControls, surfaces);
        rebuildQueue = new TreeRebuildQueue(RebuildWhenAttached);
    }

    // Raised after the entries follow a change of the tree.
    public event EventHandler? Rebuilt;

    public TreeLayout Layout => shown.LiveLayout;

    // The shown entries of the live tree, in tree order, with their children.
    public IReadOnlyList<TreeEntry> LiveEntries => shown.LiveEntries;

    public TreeSizes Sizes => new(EntryHeight, EntryGap, Indent);

    public EntryTree? EntryOf(TreeEntryKey key) => entryControls.EntryOf(key);

    public EntryTree? EntryOf(TreeNode node) => entryControls.EntryOf(node);

    // Null for an entry outside the entry window: no control is made.
    public EntryTree? RealizedEntryOf(TreeEntryKey key) => entryControls.RealizedEntryOf(key);

    public IEnumerable<EntryTree> RealizedEntries => entryControls.RealizedEntries;

    public TreePlace? ShownPlaceOf(TreeNode node) => entryControls.PlaceOf(node);

    // With no scroller, every entry has a control.
    public TreeEntryWindow EntryWindow => scroller is null ? TreeEntryWindow.All : TreeEntryWindow.Around(ViewTop, ViewHeight);

    private double ViewTop => (scroller?.Offset.Y ?? 0) - Bounds.Y;

    // Before the first layout the scroller has no viewport, so the window height stands for it.
    private double ViewHeight => scroller is { Viewport.Height: > 0 } shown ? shown.Viewport.Height : TopLevel.GetTopLevel(this)?.ClientSize.Height ?? 0;

    internal TreeSurfaces Surfaces => surfaces;

    internal Func<TreeAddLine?>? AddLineSource
    {
        set => surfaces.AddLineSource = value;
    }

    // Reads the line of the Add menu again. Only a change of the tree that waits makes a rebuild.
    internal void ShowAddLine()
    {
        ApplyTreeChanges();
        surfaces.ShowAddLine();
    }

    public void ShowDrag(TreeDragLook look)
    {
        shown.ShowDrag(look);
        InvalidateMeasure();
    }

    public void ShowLiveTree()
    {
        if (!shown.IsDragShown)
            return;

        shown.EndDrag();
        if (rebuildQueue.IsPosted)
            ApplyTreeChanges();
        else
            ShowArrangement();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        isAttached = true;
        scroller = this.FindAncestorOfType<ScrollViewer>();
        if (scroller is not null)
            scroller.ScrollChanged += OnScrollChanged;
        watch.Changed += OnTreeChanged;
        watch.HiddenChanged += OnHiddenChanged;
        WatchViewSettings(ViewSettings);
        Rebuild();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        isAttached = false;
        if (scroller is not null)
            scroller.ScrollChanged -= OnScrollChanged;
        scroller = null;
        watch.Changed -= OnTreeChanged;
        watch.HiddenChanged -= OnHiddenChanged;
        UnwatchViewSettings(ViewSettings);
        watch.Unwatch();
        base.OnDetachedFromVisualTree(e);
    }

    // The marks of the search change after IsSearchActive, so the rebuild waits for the burst.
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsSearchActiveProperty)
            rebuildQueue.Post();
        else if (change.Property == ViewSettingsProperty)
            OnViewSettingsChanged(change.GetOldValue<TreeViewSettings?>(), change.GetNewValue<TreeViewSettings?>());
        else if (isAttached && (change.Property == RootsProperty || change.Property == EntryHeightProperty
            || change.Property == EntryGapProperty || change.Property == IndentProperty))
            Rebuild();
        else if (change.Property == SelectedNodeProperty)
            surfaces.Select(SelectedNode);
        else if (change.Property == SelectedNodesProperty)
            surfaces.SelectAlso(SelectedNodes ?? []);
    }

    private void OnTreeChanged(object? sender, EventArgs e) => rebuildQueue.Post();

    // With "Visible Only", a row that hides or shows leaves or joins the shown rows.
    private void OnHiddenChanged(object? sender, EventArgs e)
    {
        surfaces.ShowMarks();
        if (ViewSettings is { ShowsVisibleOnly: true })
            rebuildQueue.Post();
    }

    private void OnViewSettingsChanged(TreeViewSettings? before, TreeViewSettings? after)
    {
        if (!isAttached)
            return;

        UnwatchViewSettings(before);
        WatchViewSettings(after);
        rebuildQueue.Post();
    }

    private void WatchViewSettings(TreeViewSettings? settings)
    {
        if (settings is not null)
            settings.PropertyChanged += OnViewSettingChanged;
    }

    private void UnwatchViewSettings(TreeViewSettings? settings)
    {
        if (settings is not null)
            settings.PropertyChanged -= OnViewSettingChanged;
    }

    private void OnViewSettingChanged(object? sender, PropertyChangedEventArgs e) => rebuildQueue.Post();

    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (!entryControls.Window.Holds(ViewTop, ViewHeight))
            ShowArrangement();
    }

    public void ApplyTreeChanges() => rebuildQueue.Run();

    // The shown entries, after a posted rebuild.
    public IReadOnlyList<TreeEntry> ShownEntries()
    {
        ApplyTreeChanges();
        return LiveEntries;
    }

    public IReadOnlyList<TreeNode> ShownNodes() => ShownEntries().Select(entry => entry.Node).OfType<TreeNode>().ToArray();

    // A new snapshot of the entries that the view shows. A drag builds its places on it.
    public TreeSnapshot ShownSnapshot() => TreeSnapshot.Of(Roots ?? [], ShownFilter);

    private void RebuildWhenAttached()
    {
        if (isAttached)
            Rebuild();
    }

    private void Rebuild()
    {
        var roots = Roots ?? [];
        watch.Watch(roots);
        shown.Arrange(roots, Sizes, ShownFilter);
        InvalidateMeasure();
        Rebuilt?.Invoke(this, EventArgs.Empty);
    }

    // True when a toggle of the view hides the row or a row above it. The search does not count.
    public bool IsHiddenByToggle(TreeNode node)
    {
        if (ViewSettings is not { } settings)
            return false;

        var filter = TreeSearchFilter.Of(settings);
        return !TreeWalk.ParentsOf(node).Prepend(node).All(filter.Shows);
    }

    internal TreeSearchFilter ShownFilter
    {
        get
        {
            if (ViewSettings is { } settings)
                return ShownFilterOf(settings);

            if (IsSearchActive)
                return TreeSearchFilter.Matches;

            return TreeSearchFilter.None;
        }
    }

    private TreeSearchFilter ShownFilterOf(TreeViewSettings settings)
    {
        if (IsSearchActive)
            return TreeSearchFilter.MatchesOf(settings);

        return TreeSearchFilter.Of(settings);
    }

    private void ShowArrangement()
    {
        shown.Show();
        InvalidateMeasure();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children)
            child.Measure(new Size(availableSize.Width, HeightOf(child)));

        var width = double.IsInfinity(availableSize.Width) ? Children.Select(child => child.DesiredSize.Width).DefaultIfEmpty(0).Max() : availableSize.Width;
        return new Size(width, shown.Layout.TotalHeight);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in Children)
            child.Arrange(RectOf(child, finalSize.Width));

        return finalSize;
    }

    private Rect RectOf(Control child, double width) => child switch
    {
        FrameTreeOutline outline => outline.RectIn(width),
        FrameTreeAdd line => line.RectIn(width, EntryGap),
        _ => new Rect(0, ArrangeTopOf(child), width, HeightOf(child))
    };

    private static double TopOf(Control child) => child is FrameTreeCard { Place: { } place } ? place.Y : GetTop(child);

    // An entry takes half of the gap above its box and half below it.
    private double ArrangeTopOf(Control child) => child is EntryTree ? TopOf(child) - EntryGap / 2 : TopOf(child);

    // An entry made outside a layout pass gets its bounds at once.
    internal void PlaceEntryNow(EntryTree entry)
    {
        entry.Measure(new Size(Bounds.Width, HeightOf(entry)));
        entry.Arrange(new Rect(0, ArrangeTopOf(entry), Bounds.Width, HeightOf(entry)));
    }

    private double HeightOf(Control child)
    {
        if (child is FrameTreeCard { Place: { } place })
            return place.AreaHeight;
        if (child is EntryTree)
            return EntryHeight + EntryGap;

        return EntryHeight;
    }
}
