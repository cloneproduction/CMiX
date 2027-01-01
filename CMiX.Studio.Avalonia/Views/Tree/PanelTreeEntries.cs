// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.UI.Themes;

namespace CMiX.Studio.Avalonia.Views.Tree;

// The entries of the tree, each one a direct child, placed by TreeLayout. Only the entries near the view of the scroller have a control.
public sealed class PanelTreeEntries : Panel
{
    public static readonly StyledProperty<IEnumerable<TreeNode>?> RootsProperty =
        AvaloniaProperty.Register<PanelTreeEntries, IEnumerable<TreeNode>?>(nameof(Roots));

    public IEnumerable<TreeNode>? Roots
    {
        get => GetValue(RootsProperty);
        set => SetValue(RootsProperty, value);
    }

    public static readonly StyledProperty<double> EntryHeightProperty =
        AvaloniaProperty.Register<PanelTreeEntries, double>(nameof(EntryHeight), TreeSizes.Default.EntryHeight);

    public double EntryHeight
    {
        get => GetValue(EntryHeightProperty);
        set => SetValue(EntryHeightProperty, value);
    }

    public static readonly StyledProperty<double> EntryGapProperty =
        AvaloniaProperty.Register<PanelTreeEntries, double>(nameof(EntryGap), TreeSizes.Default.Gap);

    public double EntryGap
    {
        get => GetValue(EntryGapProperty);
        set => SetValue(EntryGapProperty, value);
    }

    public static readonly StyledProperty<double> IndentProperty =
        AvaloniaProperty.Register<PanelTreeEntries, double>(nameof(Indent), TreeSizes.Default.Indent);

    public double Indent
    {
        get => GetValue(IndentProperty);
        set => SetValue(IndentProperty, value);
    }

    public static readonly StyledProperty<TreeNode?> SelectedNodeProperty =
        AvaloniaProperty.Register<PanelTreeEntries, TreeNode?>(nameof(SelectedNode));

    public TreeNode? SelectedNode
    {
        get => GetValue(SelectedNodeProperty);
        set => SetValue(SelectedNodeProperty, value);
    }

    public static readonly StyledProperty<IReadOnlyList<TreeNode>?> SelectedNodesProperty =
        AvaloniaProperty.Register<PanelTreeEntries, IReadOnlyList<TreeNode>?>(nameof(SelectedNodes));

    public IReadOnlyList<TreeNode>? SelectedNodes
    {
        get => GetValue(SelectedNodesProperty);
        set => SetValue(SelectedNodesProperty, value);
    }

    // During a search the entries show only the matches and their parents.
    public static readonly StyledProperty<bool> IsSearchActiveProperty =
        AvaloniaProperty.Register<PanelTreeEntries, bool>(nameof(IsSearchActive));

    public bool IsSearchActive
    {
        get => GetValue(IsSearchActiveProperty);
        set => SetValue(IsSearchActiveProperty, value);
    }

    // The toggles of the area: the kinds of rows that the entries show. Null shows every kind.
    public static readonly StyledProperty<TreeViewSettings?> ViewSettingsProperty =
        AvaloniaProperty.Register<PanelTreeEntries, TreeViewSettings?>(nameof(ViewSettings));

    public TreeViewSettings? ViewSettings
    {
        get => GetValue(ViewSettingsProperty);
        set => SetValue(ViewSettingsProperty, value);
    }

    // The time of an entry move. A test sets zero, so the entries are at their place at once.
    public static readonly StyledProperty<TimeSpan> MoveDurationProperty =
        AvaloniaProperty.Register<PanelTreeEntries, TimeSpan>(nameof(MoveDuration), ThemeMotion.Duration);

    public TimeSpan MoveDuration
    {
        get => GetValue(MoveDurationProperty);
        set => SetValue(MoveDurationProperty, value);
    }

    private readonly TreeSurfaces surfaces;
    private readonly TreeEntryControls entryControls;
    private readonly TreeShownLayout shown;
    private readonly TreeRebuildQueue rebuildQueue;
    private readonly TreeEntriesWatch watch;
    private readonly TreeEntryScroll scroll;

    private bool isAttached;

    static PanelTreeEntries()
    {
        AffectsParentArrange<PanelTreeEntries>(TreeEntryPlaces.TopProperty);
    }

    public PanelTreeEntries()
    {
        surfaces = new TreeSurfaces(this);
        entryControls = new TreeEntryControls(this, surfaces);
        shown = new TreeShownLayout(entryControls, surfaces);
        rebuildQueue = new TreeRebuildQueue(RebuildWhenAttached);
        watch = new TreeEntriesWatch(rebuildQueue, surfaces);
        scroll = new TreeEntryScroll(this, OnScrolled);
    }

    // Raised after the entries follow a change of the tree.
    public event EventHandler? Rebuilt;

    public TreeLayout Layout => shown.LiveLayout;

    // The shown entries of the live tree, in tree order, with their children.
    public IReadOnlyList<TreeEntry> LiveEntries => shown.LiveEntries;

    public TreeSizes Sizes => new(EntryHeight, EntryGap, Indent);

    public EntryTree? EntryOf(TreeEntryKey key) => entryControls.EntryOf(key);

    public EntryTree? EntryOf(TreeNode node) => entryControls.EntryOf(node);

    public TreeEntryWindow EntryWindow => scroll.Window;

    internal TreeEntryControls Controls => entryControls;

    internal TreeSurfaces Surfaces => surfaces;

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
        scroll.Attach();
        watch.Start(ViewSettings);
        Rebuild();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        isAttached = false;
        scroll.Detach();
        watch.Stop();
        base.OnDetachedFromVisualTree(e);
    }

    // The marks of the search change after IsSearchActive, so the rebuild waits for the burst.
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsSearchActiveProperty)
            rebuildQueue.Post();
        else if (change.Property == ViewSettingsProperty)
            OnViewSettingsChanged();
        else if (isAttached && (change.Property == RootsProperty || change.Property == EntryHeightProperty
            || change.Property == EntryGapProperty || change.Property == IndentProperty))
            Rebuild();
        else if (change.Property == SelectedNodeProperty)
            surfaces.Select(SelectedNode);
        else if (change.Property == SelectedNodesProperty)
            surfaces.SelectAlso(SelectedNodes ?? []);
    }

    private void OnViewSettingsChanged()
    {
        if (!isAttached)
            return;

        watch.WatchToggles(ViewSettings);
        rebuildQueue.Post();
    }

    private void OnScrolled()
    {
        if (!scroll.IsViewIn(entryControls.Window))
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
        watch.WatchRows(roots);
        shown.Arrange(roots, Sizes, ShownFilter);
        InvalidateMeasure();
        Rebuilt?.Invoke(this, EventArgs.Empty);
    }

    // True when a toggle of the view hides the row or a row above it. The search does not count.
    public bool IsHiddenByToggle(TreeNode node) =>
        !TreeWalk.ParentsOf(node).Prepend(node).All(TreeSearchFilter.Of(ViewSettings).Shows);

    internal TreeSearchFilter ShownFilter => TreeSearchFilter.For(ViewSettings, IsSearchActive);

    private void ShowArrangement()
    {
        shown.Show();
        InvalidateMeasure();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var sizes = Sizes;
        foreach (var child in Children)
            child.Measure(new Size(availableSize.Width, TreeEntryPlaces.HeightOf(child, sizes)));

        var width = double.IsInfinity(availableSize.Width) ? Children.Select(child => child.DesiredSize.Width).DefaultIfEmpty(0).Max() : availableSize.Width;
        return new Size(width, shown.Layout.TotalHeight);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var sizes = Sizes;
        foreach (var child in Children)
            child.Arrange(TreeEntryPlaces.RectOf(child, finalSize.Width, sizes));

        return finalSize;
    }

    // An entry made outside a layout pass gets its bounds at once.
    internal void PlaceEntryNow(EntryTree entry)
    {
        var sizes = Sizes;
        entry.Measure(new Size(Bounds.Width, TreeEntryPlaces.HeightOf(entry, sizes)));
        entry.Arrange(TreeEntryPlaces.RectOf(entry, Bounds.Width, sizes));
    }
}
