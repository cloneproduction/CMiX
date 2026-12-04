// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CMiX.UI.Menus;
using CMiX.UI.Modes;
using CMiX.UI.Popups;
using CMiX.UI.VisualTree;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.UI.Areas
{
    // The view of a tree of areas. Each leaf has a host that shows the LeafTemplate. A host stays a child of the panel until its leaf leaves the tree.
    // The grid layer lies over the hosts: a split is a Grid with two cells and the edge between them, and a leaf is an empty placeholder.
    // Each host takes the bounds of the placeholder of its leaf. A change of the tree rebuilds only the part of the grid layer that changed.
    public class PanelAreas : Panel
    {
        internal const string EdgeClass = "edge";

        public static readonly StyledProperty<AreaTree?> TreeProperty =
            AvaloniaProperty.Register<PanelAreas, AreaTree?>(nameof(Tree));

        public static readonly StyledProperty<IDataTemplate?> LeafTemplateProperty =
            AvaloniaProperty.Register<PanelAreas, IDataTemplate?>(nameof(LeafTemplate));

        public static readonly StyledProperty<KeyGesture?> MaximizeGestureProperty =
            AvaloniaProperty.Register<PanelAreas, KeyGesture?>(nameof(MaximizeGesture));

        private const string SplitterColumnOverlapKey = "SplitterColumnOverlap";
        private const string SplitterRowOverlapKey = "SplitterRowOverlap";
        private const string SplitterIndicatorSizeKey = "SplitterIndicatorSize";
        private const string SplitterSizeKey = "SplitterSize";
        private const string SplitLineBrushKey = "OutlineWidgetHoverBrush";
        internal const string SplitHighlightBrushKey = "RowHoverBrush";
        private const string SplitHighlightCornerRadiusKey = "CornerRadiusAll";

        private static readonly StyledProperty<double> SplitterIndicatorSizeTokenProperty =
            AvaloniaProperty.Register<PanelAreas, double>("SplitterIndicatorSizeToken");

        private static readonly StyledProperty<double> SplitterSizeTokenProperty =
            AvaloniaProperty.Register<PanelAreas, double>("SplitterSizeToken");

        private static readonly StyledProperty<Thickness> SplitterColumnOverlapTokenProperty =
            AvaloniaProperty.Register<PanelAreas, Thickness>("SplitterColumnOverlapToken");

        private static readonly StyledProperty<Thickness> SplitterRowOverlapTokenProperty =
            AvaloniaProperty.Register<PanelAreas, Thickness>("SplitterRowOverlapToken");

        private readonly Dictionary<AreaLeaf, Border> hosts = new();
        private readonly Dictionary<AreaLeaf, Control> placeholders = new();
        private readonly Dictionary<AreaSplit, AreaSplitGrid> grids = new();
        private readonly Panel gridLayer = new();
        private readonly Dictionary<Control, ContextMenu> openMenus = new();
        private readonly Border splitLine = new();
        private readonly Border splitHighlight = new();
        private bool prepared;
        private Point? lastPointer;
        private AreaSplitMode? splitMode;
        private PressEndsMode? splitPress;

        public PanelAreas()
        {
            ToggleMaximizeCommand = new RelayCommand(ToggleMaximize);
        }

        public AreaTree? Tree
        {
            get => GetValue(TreeProperty);
            set => SetValue(TreeProperty, value);
        }

        // Builds the content of a leaf. The leaf is the data context of the content.
        public IDataTemplate? LeafTemplate
        {
            get => GetValue(LeafTemplateProperty);
            set => SetValue(LeafTemplateProperty, value);
        }

        // The gesture of ToggleMaximizeCommand. The Area menu shows it on its row.
        public KeyGesture? MaximizeGesture
        {
            get => GetValue(MaximizeGestureProperty);
            set => SetValue(MaximizeGestureProperty, value);
        }

        // The leaf whose host the pointer entered last.
        public AreaLeaf? AreaUnderPointer { get; private set; }

        // Restores the tree when an area is maximized. Else maximizes the area under the pointer.
        public ICommand ToggleMaximizeCommand { get; }

        // The host of the leaf, or null when the leaf is not in the tree.
        internal Border? HostOf(AreaLeaf leaf)
        {
            if (hosts.TryGetValue(leaf, out var host))
            {
                return host;
            }

            return null;
        }

        // The leaf whose host holds the control, or null when no host holds it.
        internal AreaLeaf? LeafOf(Control control)
        {
            foreach (var pair in hosts)
            {
                if (VisualContainment.Contains(pair.Value, control))
                {
                    return pair.Key;
                }
            }

            return null;
        }

        // The open Area menu of a host or an edge, or null when it shows none.
        internal ContextMenu? OpenMenuOf(Control owner)
        {
            if (openMenus.TryGetValue(owner, out var menu))
            {
                return menu;
            }

            return null;
        }

        // The line that shows where a split goes while the split mode runs.
        internal Border SplitLine => splitLine;

        // The surface over the area that the split mode splits, while the mode runs.
        internal Border SplitHighlight => splitHighlight;

        // The split mode that runs, or null.
        internal AreaSplitMode? SplitMode => splitMode;

        // Starts the split mode of the area: a line follows the pointer, a left press splits the area at the line, a right press or Escape cancels.
        internal void StartSplit(AreaLeaf area, SplitDirection direction)
        {
            splitMode?.CancelMode();
            if (!hosts.TryGetValue(area, out var host))
            {
                return;
            }

            var mode = new AreaSplitMode(this, area, direction, host.Bounds, LeastHeightOf(area));
            var press = PressEndsMode.StartTakingClick(host, mode);
            if (press == null)
            {
                return;
            }

            splitMode = mode;
            splitPress = press;
            mode.MoveTo(lastPointer ?? host.Bounds.Center);
            splitLine.IsVisible = true;
            splitHighlight.IsVisible = true;
            splitHighlight.IsHitTestVisible = true;
            splitHighlight.Cursor = new Cursor(mode.CursorType);
            InvalidateArrange();
        }

        // The mode calls it when it ends. The line hides and the handlers of the mode go away.
        internal void EndSplit(AreaSplitMode mode)
        {
            if (mode != splitMode)
            {
                return;
            }

            splitPress?.Dispose();
            splitMode = null;
            splitPress = null;
            splitLine.IsVisible = false;
            splitHighlight.IsVisible = false;
            splitHighlight.IsHitTestVisible = false;
            splitHighlight.Cursor = null;
            InvalidateArrange();
        }

        // The content can handle a move, so the panel reads it on the way in.
        private void OnPointerMovedInPanel(object? sender, PointerEventArgs e)
        {
            var point = e.GetPosition(this);
            lastPointer = point;
            if (splitMode == null)
            {
                return;
            }

            splitMode.MoveToAreaAt(point);
        }

        // The maximized area alone, or every area of the tree.
        internal IEnumerable<AreaLeaf> LeavesShown()
        {
            if (Tree?.Maximized != null)
            {
                return new[] { Tree.Maximized };
            }

            return hosts.Keys;
        }

        // The edge between the two cells of the split, or null when the split is not in the tree.
        internal GridSplitterEdge? EdgeOf(AreaSplit split)
        {
            if (grids.TryGetValue(split, out var grid))
            {
                return grid.Edge;
            }

            return null;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == TreeProperty)
            {
                ReplaceTree(change.GetOldValue<AreaTree?>(), change.GetNewValue<AreaTree?>());
            }
            else if (change.Property == LeafTemplateProperty)
            {
                RebuildLeafContents();
            }
            else if (change.Property == SplitterColumnOverlapTokenProperty || change.Property == SplitterRowOverlapTokenProperty)
            {
                ApplyOverlaps();
                ApplyLeastHeights();
            }
            else if (change.Property == SplitterSizeTokenProperty)
            {
                ApplyLeastHeights();
            }
            else if (change.Property == SplitterIndicatorSizeTokenProperty)
            {
                InvalidateArrange();
            }
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Prepare();
            ShowTree(Tree);
        }

        // The tree and its splits keep no reference to a detached panel, so a closed window does not stay alive.
        // The hosts, the placeholders and the grids stay, so a panel that is attached again shows the same hosts.
        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            splitMode?.CancelMode();
            Unwatch(Tree);
        }

        // The grid layer gives the size. A host takes the size of its cell. When a leaf is maximized, its host gives the size.
        protected override Size MeasureOverride(Size availableSize)
        {
            gridLayer.Measure(availableSize);
            var maximized = Tree?.Maximized;
            if (maximized != null && hosts.TryGetValue(maximized, out var host))
            {
                host.Measure(availableSize);
                return host.DesiredSize;
            }

            return gridLayer.DesiredSize;
        }

        // The grid layer is arranged first, so each placeholder has its bounds when its host is arranged.
        protected override Size ArrangeOverride(Size finalSize)
        {
            var all = new Rect(finalSize);
            gridLayer.Arrange(all);
            foreach (var pair in hosts)
            {
                var bounds = HostBoundsOf(pair.Key, all);
                pair.Value.Measure(bounds.Size);
                pair.Value.Arrange(bounds);
            }

            if (splitMode != null)
            {
                splitHighlight.Measure(splitMode.Bounds.Size);
                splitHighlight.Arrange(splitMode.Bounds);
                var line = splitMode.LineBounds(GetValue(SplitterIndicatorSizeTokenProperty));
                splitLine.Measure(line.Size);
                splitLine.Arrange(line);
            }

            return finalSize;
        }

        // The maximized leaf fills the panel. Another leaf takes the bounds of its placeholder.
        internal Rect HostBoundsOf(AreaLeaf leaf, Rect all)
        {
            if (leaf == Tree?.Maximized)
            {
                return all;
            }

            if (!placeholders.TryGetValue(leaf, out var placeholder))
            {
                return default;
            }

            return BoundsInPanel(placeholder);
        }

        private Rect BoundsInPanel(Visual placeholder)
        {
            var position = placeholder.Bounds.Position;
            var parent = placeholder.GetVisualParent();
            while (parent != null && parent != this)
            {
                position += parent.Bounds.Position;
                parent = parent.GetVisualParent();
            }

            return new Rect(position, placeholder.Bounds.Size);
        }

        // A grid or a placeholder that moves moves the host of its leaf.
        private void OnCellPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == BoundsProperty)
            {
                InvalidateArrange();
            }
        }

        // The grid layer, the split highlight, the split line and the tokens come at the first attach, because a constructor only assigns fields.
        // The highlight lies over the grid layer, and the split line is the last child over the highlight.
        private void Prepare()
        {
            if (prepared)
            {
                return;
            }

            prepared = true;
            Children.Add(gridLayer);
            splitHighlight.IsVisible = false;
            splitHighlight.IsHitTestVisible = false;
            Children.Add(splitHighlight);
            splitLine.IsVisible = false;
            splitLine.IsHitTestVisible = false;
            Children.Add(splitLine);
            this.Bind(SplitterColumnOverlapTokenProperty, this.GetResourceObservable(SplitterColumnOverlapKey));
            this.Bind(SplitterRowOverlapTokenProperty, this.GetResourceObservable(SplitterRowOverlapKey));
            this.Bind(SplitterIndicatorSizeTokenProperty, this.GetResourceObservable(SplitterIndicatorSizeKey));
            this.Bind(SplitterSizeTokenProperty, this.GetResourceObservable(SplitterSizeKey));
            splitLine.Bind(Border.BackgroundProperty, this.GetResourceObservable(SplitLineBrushKey));
            splitHighlight.Bind(Border.BackgroundProperty, this.GetResourceObservable(SplitHighlightBrushKey));
            splitHighlight.Bind(Border.CornerRadiusProperty, this.GetResourceObservable(SplitHighlightCornerRadiusKey));
            AddHandler(PointerMovedEvent, OnPointerMovedInPanel, RoutingStrategies.Tunnel, handledEventsToo: true);
        }

        // A panel that is not in the visual tree shows the new tree when it is attached.
        private void ReplaceTree(AreaTree? oldTree, AreaTree? newTree)
        {
            Unwatch(oldTree);
            ForgetAll();
            if (this.GetVisualRoot() == null)
            {
                return;
            }

            ShowTree(newTree);
        }

        // The views that the panel has already stay. A change of the tree while the panel was detached shows now.
        private void ShowTree(AreaTree? tree)
        {
            if (tree == null)
            {
                return;
            }

            tree.PropertyChanged += OnTreeChanged;
            Prune();
            foreach (var pair in grids.ToList())
            {
                pair.Key.PropertyChanged += OnSplitChanged;
                pair.Value.LayOutCells();
                pair.Value.PlaceCells();
            }

            ShowRoot(tree);
            ShowHosts();
            ApplyLeastHeights();
        }

        private void Unwatch(AreaTree? tree)
        {
            if (tree != null)
            {
                tree.PropertyChanged -= OnTreeChanged;
            }

            foreach (var split in grids.Keys)
            {
                split.PropertyChanged -= OnSplitChanged;
            }
        }

        private void OnTreeChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (Tree == null)
            {
                return;
            }

            if (e.PropertyName == nameof(AreaTree.Root))
            {
                ShowRoot(Tree);
                Prune();
                ShowHosts();
                ApplyLeastHeights();
            }
            else if (e.PropertyName == nameof(AreaTree.Maximized))
            {
                ShowHosts();
            }
        }

        private void ToggleMaximize()
        {
            if (Tree == null)
            {
                return;
            }

            var area = Tree.Maximized ?? AreaUnderPointer;
            if (area == null)
            {
                return;
            }

            Tree.ToggleMaximizeArea(area);
        }

        private void ShowRoot(AreaTree tree)
        {
            gridLayer.Children.Clear();
            gridLayer.Children.Add(ViewOf(tree.Root));
        }

        // When a leaf is maximized, only its host shows and the grid layer hides. The grids stay alive, so a restore keeps the ratios.
        private void ShowHosts()
        {
            var maximized = Tree?.Maximized;
            var focusedLeaf = FocusedLeaf();
            gridLayer.IsVisible = maximized == null;
            foreach (var pair in hosts)
            {
                pair.Value.IsVisible = maximized == null || pair.Key == maximized;
            }

            if (maximized != null && focusedLeaf != null && focusedLeaf != maximized)
            {
                FocusFirstIn(maximized);
            }

            InvalidateArrange();
        }

        // The leaf whose host holds the focus, or null when the focus is outside the hosts.
        private AreaLeaf? FocusedLeaf()
        {
            if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is not Control focused)
            {
                return null;
            }

            return LeafOf(focused);
        }

        // A hidden control loses the focus. The focus goes to the first control of the host that can take it.
        private void FocusFirstIn(AreaLeaf leaf)
        {
            if (!hosts.TryGetValue(leaf, out var host))
            {
                return;
            }

            var target = host.GetSelfAndVisualDescendants().OfType<InputElement>()
                .FirstOrDefault(element => element.Focusable && element.IsEffectivelyEnabled && element.IsEffectivelyVisible);
            target?.Focus();
        }

        private void OnSplitChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (sender is not AreaSplit split || !grids.TryGetValue(split, out var grid))
            {
                return;
            }

            if (e.PropertyName == nameof(AreaSplit.First) || e.PropertyName == nameof(AreaSplit.Second))
            {
                grid.PlaceCells();
                Prune();
                ShowHosts();
                ApplyLeastHeights();
            }
            else if (e.PropertyName == nameof(AreaSplit.Ratio))
            {
                grid.ApplyRatio();
            }
            else if (e.PropertyName == nameof(AreaSplit.Direction))
            {
                grid.LayOutCells();
            }
        }

        // The view of the node in the grid layer, taken out of its old place. A node that has no view yet gets a new one.
        internal Control ViewOf(AreaNode node)
        {
            if (node is AreaLeaf leaf)
            {
                if (placeholders.TryGetValue(leaf, out var placeholder))
                {
                    return Detached(placeholder);
                }

                return CreateLeaf(leaf);
            }

            var split = (AreaSplit)node;
            if (grids.TryGetValue(split, out var grid))
            {
                return Detached(grid.Grid);
            }

            return CreateGrid(split);
        }

        private static Control Detached(Control view)
        {
            if (view.Parent is Panel panel)
            {
                panel.Children.Remove(view);
            }

            return view;
        }

        // Makes the host of the leaf and the placeholder that gives the host its bounds.
        private Control CreateLeaf(AreaLeaf leaf)
        {
            CreateHost(leaf);
            var placeholder = new Control();
            placeholder.PropertyChanged += OnCellPropertyChanged;
            placeholders[leaf] = placeholder;
            return placeholder;
        }

        private void CreateHost(AreaLeaf leaf)
        {
            var host = new Border { DataContext = leaf };
            host.Child = BuildContent(leaf);
            host.PointerEntered += (s, e) => AreaUnderPointer = leaf;
            AreaOptionsMenu.AttachToHost(this, leaf, host);
            Children.Insert(HostIndexOf(leaf), host);
            hosts[leaf] = host;
        }

        // A new host goes before the host of the next leaf in reading order, so the Tab key goes through the areas in that order.
        // The grid layer stays the last child, so it lies over the hosts.
        private int HostIndexOf(AreaLeaf leaf)
        {
            var end = Children.IndexOf(gridLayer);
            if (Tree == null)
            {
                return end;
            }

            var after = false;
            foreach (var other in Tree.Leaves())
            {
                if (after && hosts.TryGetValue(other, out var next))
                {
                    return Children.IndexOf(next);
                }

                if (other == leaf)
                {
                    after = true;
                }
            }

            return end;
        }

        // The menu replaces the menu that the owner showed before. The owner does not keep the menu, so each right click builds a new one.
        internal void OpenMenu(Control owner, ContextMenu menu, Point point)
        {
            OpenMenuOf(owner)?.Close();
            openMenus[owner] = menu;
            menu.Closed += (s, args) =>
            {
                if (OpenMenuOf(owner) == menu)
                {
                    openMenus.Remove(owner);
                }
            };
            ContextMenuTitled.OpenUnderCursor(menu, owner, point);
        }

        private Control? BuildContent(AreaLeaf leaf)
        {
            if (LeafTemplate != null)
            {
                return LeafTemplate.Build(leaf);
            }

            var key = new TextBlock();
            key.Bind(TextBlock.TextProperty, new Binding(nameof(AreaLeaf.Key)));
            return key;
        }

        private Grid CreateGrid(AreaSplit split)
        {
            var grid = AreaSplitGrid.Create(this, split);
            grid.Grid.PropertyChanged += OnCellPropertyChanged;
            AreaOptionsMenu.AttachToEdge(this, split, grid.Edge);
            grids[split] = grid;
            split.PropertyChanged += OnSplitChanged;
            grid.LayOutCells();
            grid.PlaceCells();
            return grid.Grid;
        }

        private void ApplyOverlaps()
        {
            foreach (var pair in grids)
            {
                pair.Value.ApplyOverlap();
            }
        }

        // The margin that puts an edge over the line between its two cells.
        internal Thickness EdgeOverlap(SplitDirection direction)
        {
            if (direction == SplitDirection.Horizontal)
            {
                return GetValue(SplitterColumnOverlapTokenProperty);
            }

            return GetValue(SplitterRowOverlapTokenProperty);
        }

        // Each cell of a stacked split is never lower than the least height of the area that it shows.
        internal void ApplyLeastHeights()
        {
            foreach (var pair in grids)
            {
                pair.Value.ApplyLeastHeight();
            }
        }

        // A leaf needs the least height of its content. A stacked split needs its two areas and its edge. A split side by side needs its higher area.
        internal double LeastHeightOf(AreaNode node)
        {
            if (node is AreaLeaf leaf)
            {
                return LeastHeightOfContent(leaf);
            }

            var split = (AreaSplit)node;
            var first = LeastHeightOf(split.First);
            var second = LeastHeightOf(split.Second);
            if (split.Direction == SplitDirection.Horizontal)
            {
                return Math.Max(first, second);
            }

            return first + EdgeRowHeight() + second;
        }

        private double LeastHeightOfContent(AreaLeaf leaf)
        {
            if (!hosts.TryGetValue(leaf, out var host) || host.Child == null)
            {
                return 0;
            }

            return AreaLeastHeight.GetValue(host.Child);
        }

        // The height of the row of the edge: the edge goes past its row by the overlap on each side.
        private double EdgeRowHeight()
        {
            var overlap = GetValue(SplitterRowOverlapTokenProperty);
            return Math.Max(0, GetValue(SplitterSizeTokenProperty) + overlap.Top + overlap.Bottom);
        }

        private void RebuildLeafContents()
        {
            foreach (var pair in hosts)
            {
                pair.Value.Child = BuildContent(pair.Key);
            }

            ApplyLeastHeights();
        }

        // A host whose leaf left the tree leaves the panel.
        private void Prune()
        {
            if (Tree == null)
            {
                return;
            }

            var live = new HashSet<AreaNode>(Tree.Nodes());
            foreach (var leaf in hosts.Keys.Where(leaf => !live.Contains(leaf)).ToList())
            {
                ForgetLeaf(leaf);
            }

            foreach (var split in grids.Keys.Where(split => !live.Contains(split)).ToList())
            {
                split.PropertyChanged -= OnSplitChanged;
                grids.Remove(split);
            }

            if (AreaUnderPointer != null && !live.Contains(AreaUnderPointer))
            {
                AreaUnderPointer = null;
            }

            if (splitMode != null && !live.Contains(splitMode.Area))
            {
                splitMode.CancelMode();
            }
        }

        private void ForgetLeaf(AreaLeaf leaf)
        {
            Children.Remove(hosts[leaf]);
            hosts.Remove(leaf);
            placeholders.Remove(leaf);
        }

        private void ForgetAll()
        {
            splitMode?.CancelMode();
            foreach (var split in grids.Keys)
            {
                split.PropertyChanged -= OnSplitChanged;
            }

            foreach (var leaf in hosts.Keys.ToList())
            {
                ForgetLeaf(leaf);
            }

            grids.Clear();
            gridLayer.Children.Clear();
            AreaUnderPointer = null;
        }
    }
}
