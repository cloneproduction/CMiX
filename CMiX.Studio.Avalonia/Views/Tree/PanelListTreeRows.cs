// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.ViewModels.Tree.Layout;
using CMiX.Studio.Avalonia.ViewModels.Tree.Move;
using CMiX.Studio.Avalonia.ViewModels.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree.Rows;

namespace CMiX.Studio.Avalonia.Views
{
    // The rows of the tree, each one a direct child, placed by ListTreeLayout. Only the rows near the view of the scroller have a control.
    public sealed partial class PanelListTreeRows : Panel
    {
        private readonly ListTreeNodeWatch watch = new();
        private readonly ListTreeSurfaces surfaces;
        private readonly ListTreeRowControls rowControls;
        private readonly ListTreeShownLayout shown;
        private readonly ListTreeRebuildQueue rebuildQueue;

        private bool isAttached;
        private ScrollViewer? scroller;

        static PanelListTreeRows()
        {
            AffectsParentArrange<PanelListTreeRows>(TopProperty);
        }

        public PanelListTreeRows()
        {
            surfaces = new ListTreeSurfaces(this);
            rowControls = new ListTreeRowControls(this, surfaces);
            shown = new ListTreeShownLayout(rowControls, surfaces);
            rebuildQueue = new ListTreeRebuildQueue(RebuildWhenAttached);
        }

        public ListTreeLayout Layout => shown.LiveLayout;

        // The shown rows of the live tree, in tree order, with their children.
        public IReadOnlyList<ListTreeRow> LiveRows => shown.LiveRows;

        public ListTreeSizes Sizes => new(RowHeight, RowGap, Indent);

        public RowListTree? RowOf(ListTreeRowKey key) => rowControls.RowOf(key);

        public RowListTree? RowOf(TreeNode node) => rowControls.RowOf(node);

        // Null for a row outside the row window: no control is made.
        public RowListTree? RealizedRowOf(ListTreeRowKey key) => rowControls.RealizedRowOf(key);

        public IEnumerable<RowListTree> RealizedRows => rowControls.RealizedRows;

        public ListTreePlace? ShownPlaceOf(TreeNode node) => rowControls.PlaceOf(node);

        // With no scroller, every row has a control.
        public ListTreeRowWindow RowWindow => scroller == null ? ListTreeRowWindow.All : ListTreeRowWindow.Around(ViewTop, ViewHeight);

        private double ViewTop => (scroller?.Offset.Y ?? 0) - Bounds.Y;

        // Before the first layout the scroller has no viewport, so the window height stands for it.
        private double ViewHeight => scroller is { Viewport.Height: > 0 } shown ? shown.Viewport.Height : TopLevel.GetTopLevel(this)?.ClientSize.Height ?? 0;

        internal ListTreeSurfaces Surfaces => surfaces;

        public void ShowDrag(ListTreeDragLook look)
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
            if (scroller != null)
                scroller.ScrollChanged += OnScrollChanged;
            watch.Changed += OnTreeChanged;
            watch.HiddenChanged += OnHiddenChanged;
            Rebuild();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            isAttached = false;
            if (scroller != null)
                scroller.ScrollChanged -= OnScrollChanged;
            scroller = null;
            watch.Changed -= OnTreeChanged;
            watch.HiddenChanged -= OnHiddenChanged;
            watch.Unwatch();
            base.OnDetachedFromVisualTree(e);
        }

        // The marks of the search change after IsSearchActive, so the rebuild waits for the burst.
        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == IsSearchActiveProperty)
                rebuildQueue.Post();
            else if (isAttached && (change.Property == RootsProperty || change.Property == RowHeightProperty
                || change.Property == RowGapProperty || change.Property == IndentProperty))
                Rebuild();
            else if (change.Property == SelectedNodeProperty)
                surfaces.Select(SelectedNode);
            else if (change.Property == SelectedNodesProperty)
                surfaces.SelectAlso(SelectedNodes ?? Array.Empty<TreeNode>());
        }

        private void OnTreeChanged(object? sender, EventArgs e) => rebuildQueue.Post();

        private void OnHiddenChanged(object? sender, EventArgs e) => surfaces.ShowMarks();

        private void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
        {
            if (!rowControls.Window.Holds(ViewTop, ViewHeight))
                ShowArrangement();
        }

        public void ApplyTreeChanges() => rebuildQueue.Run();

        // The shown rows, after a posted rebuild.
        public IReadOnlyList<ListTreeRow> ShownRows()
        {
            ApplyTreeChanges();
            return LiveRows;
        }

        public IReadOnlyList<TreeNode> ShownNodes() => ShownRows().Select(row => row.Node).OfType<TreeNode>().ToArray();

        private void RebuildWhenAttached()
        {
            if (isAttached)
                Rebuild();
        }

        private void Rebuild()
        {
            var roots = Roots ?? Array.Empty<TreeNode>();
            watch.Watch(roots);
            shown.Arrange(roots, Sizes, SearchFilter);
            InvalidateMeasure();
        }

        private ListTreeSearchFilter SearchFilter
        {
            get
            {
                if (IsSearchActive)
                    return ListTreeSearchFilter.Matches;

                return ListTreeSearchFilter.None;
            }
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
                child.Arrange(child is FrameListTreeOutline outline ? outline.RectIn(finalSize.Width) : new Rect(0, ArrangeTopOf(child), finalSize.Width, HeightOf(child)));

            return finalSize;
        }

        private static double TopOf(Control child) => child is FrameListTreeCard { Place: { } place } ? place.Y : GetTop(child);

        // A row takes half of the gap above its box and half below it.
        private double ArrangeTopOf(Control child) => child is RowListTree ? TopOf(child) - RowGap / 2 : TopOf(child);

        // A row made outside a layout pass gets its bounds at once.
        internal void PlaceRowNow(RowListTree row)
        {
            row.Measure(new Size(Bounds.Width, HeightOf(row)));
            row.Arrange(new Rect(0, ArrangeTopOf(row), Bounds.Width, HeightOf(row)));
        }

        private double HeightOf(Control child)
        {
            if (child is FrameListTreeCard { Place: { } place })
                return place.AreaHeight;
            if (child is RowListTree)
                return RowHeight + RowGap;

            return RowHeight;
        }
    }
}
