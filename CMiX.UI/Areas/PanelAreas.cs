// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Menus;
using CMiX.UI.VisualTree;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.UI.Areas
{
    // The view of a tree of areas. A split is a Grid with two cells and the edge between them. A leaf is a host that shows the LeafTemplate.
    // A change of the tree rebuilds only the part that changed. A leaf that stays keeps its host and its content.
    public class PanelAreas : Decorator
    {
        public const string AreaMinSizeKey = "AreaMinSize";
        internal const string EdgeClass = "edge";
        private const string EdgeThemeKey = "GridSplitterCMiX";
        private const string EdgeSizeKey = "SplitterSize";
        private const string EdgeColumnOverlapKey = "SplitterColumnOverlap";
        private const string EdgeRowOverlapKey = "SplitterRowOverlap";
        private const int FirstCell = 0;
        private const int EdgeCell = 1;
        private const int SecondCell = 2;

        public static readonly StyledProperty<AreaTree?> TreeProperty =
            AvaloniaProperty.Register<PanelAreas, AreaTree?>(nameof(Tree));

        public static readonly StyledProperty<IDataTemplate?> LeafTemplateProperty =
            AvaloniaProperty.Register<PanelAreas, IDataTemplate?>(nameof(LeafTemplate));

        public static readonly StyledProperty<object?> LeafContextProperty =
            AvaloniaProperty.Register<PanelAreas, object?>(nameof(LeafContext));

        // The LeafContext, set on each host. The content inherits it, so a move of the host does not break it.
        public static readonly AttachedProperty<object?> ContextProperty =
            AvaloniaProperty.RegisterAttached<PanelAreas, Control, object?>("Context", inherits: true);

        public static readonly StyledProperty<KeyGesture?> MaximizeGestureProperty =
            AvaloniaProperty.Register<PanelAreas, KeyGesture?>(nameof(MaximizeGesture));

        // Marks the line and the Area row that an opening of a menu added, so the next opening replaces them.
        private static readonly AttachedProperty<bool> IsAreaEntryProperty =
            AvaloniaProperty.RegisterAttached<PanelAreas, MenuItem, bool>("IsAreaEntry");

        private readonly Dictionary<AreaLeaf, Border> hosts = new();
        private readonly Dictionary<AreaSplit, SplitGrid> grids = new();

        static PanelAreas()
        {
            MenuBase.IsOpenProperty.Changed.AddClassHandler<ContextMenu>(OnMenuIsOpenChanged);
        }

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

        // The data that the content of every leaf reads through PanelAreas.Context.
        public object? LeafContext
        {
            get => GetValue(LeafContextProperty);
            set => SetValue(LeafContextProperty, value);
        }

        public static object? GetContext(Control control) => control.GetValue(ContextProperty);

        public static void SetContext(Control control, object? value) => control.SetValue(ContextProperty, value);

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

        // The host of the leaf, or null when the leaf is not shown.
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

        // The edge between the two cells of the split, or null when the split is not shown.
        internal GridSplitter? EdgeOf(AreaSplit split)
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
            else if (change.Property == LeafContextProperty)
            {
                SetLeafContexts();
            }
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            ShowTree(Tree);
        }

        // The tree and its splits keep no reference to a detached panel, so a closed window does not stay alive.
        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            HideTree(Tree);
        }

        // A panel that is not in the visual tree shows the tree when it is attached.
        private void ReplaceTree(AreaTree? oldTree, AreaTree? newTree)
        {
            if (this.GetVisualRoot() == null)
            {
                return;
            }

            HideTree(oldTree);
            ShowTree(newTree);
        }

        private void ShowTree(AreaTree? tree)
        {
            if (tree == null)
            {
                return;
            }

            tree.PropertyChanged += OnTreeChanged;
            ShowAreas(tree);
        }

        private void HideTree(AreaTree? tree)
        {
            if (tree != null)
            {
                tree.PropertyChanged -= OnTreeChanged;
            }

            ForgetAll();
        }

        private void OnTreeChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (Tree == null)
            {
                return;
            }

            if (e.PropertyName == nameof(AreaTree.Root))
            {
                ShowAreas(Tree);
                Prune();
            }
            else if (e.PropertyName == nameof(AreaTree.Maximized))
            {
                ShowAreas(Tree);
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

        // Shows the tree with each host in its cell. A maximized leaf then leaves its cell and becomes the one child.
        // The grids stay alive while a leaf is maximized, so a restore keeps the ratios.
        // The view of the root stays when it already is the child, so a maximize moves only the one host.
        private void ShowAreas(AreaTree tree)
        {
            var root = ShownViewOf(tree.Root);
            if (root == null || Child != root)
            {
                Child = ViewOf(tree.Root);
            }

            PlaceHostsBack(tree.Root);
            ShowMaximized();
        }

        private void ShowMaximized()
        {
            var leaf = Tree?.Maximized;
            if (leaf == null)
            {
                return;
            }

            var host = HostOf(leaf);
            if (host == null || host.Parent == this)
            {
                return;
            }

            Detach(host);
            Child = host;
        }

        // Puts each host that left its cell back into the cell of its leaf.
        private void PlaceHostsBack(AreaNode node)
        {
            if (node is not AreaSplit split || !grids.TryGetValue(split, out var grid))
            {
                return;
            }

            PlaceHostBack(split, grid, AreaSide.First);
            PlaceHostBack(split, grid, AreaSide.Second);
        }

        private void PlaceHostBack(AreaSplit split, SplitGrid grid, AreaSide side)
        {
            var child = split.ChildAt(side);
            if (child is AreaLeaf leaf && hosts.TryGetValue(leaf, out var host) && host.Parent != grid.Grid)
            {
                PlaceCell(split, grid, side);
            }

            PlaceHostsBack(child);
        }

        private void OnSplitChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (sender is not AreaSplit split || !grids.TryGetValue(split, out var grid))
            {
                return;
            }

            if (e.PropertyName == nameof(AreaSplit.First))
            {
                OnChildChanged(split, grid, AreaSide.First);
            }
            else if (e.PropertyName == nameof(AreaSplit.Second))
            {
                OnChildChanged(split, grid, AreaSide.Second);
            }
            else if (e.PropertyName == nameof(AreaSplit.Ratio))
            {
                ApplyRatio(split, grid);
            }
            else if (e.PropertyName == nameof(AreaSplit.Direction))
            {
                LayOutCells(split, grid);
            }
        }

        private void OnChildChanged(AreaSplit split, SplitGrid grid, AreaSide side)
        {
            PlaceCell(split, grid, side);
            ShowMaximized();
            Prune();
        }

        // The control of the node, or null when the node has no control yet. The control stays in its place.
        private Control? ShownViewOf(AreaNode node)
        {
            if (node is AreaLeaf leaf)
            {
                return HostOf(leaf);
            }

            if (grids.TryGetValue((AreaSplit)node, out var grid))
            {
                return grid.Grid;
            }

            return null;
        }

        // The control of the node, taken out of its old place. A node that has no control yet gets a new one.
        private Control ViewOf(AreaNode node)
        {
            if (node is AreaLeaf leaf)
            {
                if (hosts.TryGetValue(leaf, out var host))
                {
                    Detach(host);
                    return host;
                }

                return CreateHost(leaf);
            }

            var split = (AreaSplit)node;
            if (grids.TryGetValue(split, out var grid))
            {
                Detach(grid.Grid);
                return grid.Grid;
            }

            return CreateGrid(split);
        }

        private Border CreateHost(AreaLeaf leaf)
        {
            var host = new Border { DataContext = leaf };
            SetContext(host, LeafContext);
            host.Child = BuildContent(leaf);
            host.PointerEntered += (s, e) => AreaUnderPointer = leaf;
            host.AddHandler(ContextRequestedEvent, (s, e) => OnHostContextRequested(leaf, host, e));
            hosts[leaf] = host;
            return host;
        }

        // A right click that no content handles opens the Area menu. A text box and a popup keep their right click.
        private void OnHostContextRequested(AreaLeaf leaf, Border host, ContextRequestedEventArgs e)
        {
            if (Tree == null)
            {
                return;
            }

            if (ContextMenuGuard.FromPopup(host, e) || FromTextBox(host, e))
            {
                return;
            }

            OpenMenu(host, AreaOptionsMenu.BuildForArea(this, leaf, host));
            e.Handled = true;
        }

        // The menu replaces the menu that the owner showed before.
        private static void OpenMenu(Control owner, ContextMenu menu)
        {
            owner.ContextMenu?.Close();
            menu.Closed += (s, args) => Dispatcher.UIThread.Post(() => ForgetMenu(owner, menu));
            owner.ContextMenu = menu;
            menu.Open(owner);
        }

        // A closed Area menu leaves its owner, so it does not open for a right click that the owner lets pass.
        private static void ForgetMenu(Control owner, ContextMenu menu)
        {
            if (owner.ContextMenu == menu && !menu.IsOpen)
            {
                owner.ContextMenu = null;
            }
        }

        // A right click in a text box is the cancel of its edit, so the text box keeps it.
        private static bool FromTextBox(Control host, ContextRequestedEventArgs e)
        {
            var part = e.Source as Visual;
            while (part != null && part != host)
            {
                if (part is TextBox)
                {
                    return true;
                }

                part = part.GetVisualParent();
            }

            return false;
        }

        // A context menu inside the content of an area gets, each time it opens, a line and the Area row with the rows of that area.
        private static void OnMenuIsOpenChanged(ContextMenu menu, AvaloniaPropertyChangedEventArgs e)
        {
            if (!e.GetNewValue<bool>())
            {
                return;
            }

            if (menu.Parent is not Popup { Parent: Control owner })
            {
                return;
            }

            var panel = owner.FindAncestorOfType<PanelAreas>();
            if (panel == null || panel.Tree == null)
            {
                return;
            }

            var leaf = panel.LeafOf(owner);
            if (leaf == null || panel.HostOf(leaf) == owner)
            {
                return;
            }

            panel.AddAreaEntry(menu, leaf);
        }

        // The rows are built at each opening, so they follow the tree. The rows of the opening before go first.
        private void AddAreaEntry(ContextMenu menu, AreaLeaf leaf)
        {
            var line = new MenuItem { Header = AreaOptionsMenu.LineHeader };
            line.SetValue(IsAreaEntryProperty, true);
            var entry = new MenuItem { Header = AreaOptionsMenu.Title, ItemsSource = AreaOptionsMenu.AreaRows(this, leaf) };
            entry.SetValue(IsAreaEntryProperty, true);
            MenuAnchor.SetId(entry, AreaOptionsMenu.EntryId);

            // A menu that shows a list cannot take more items, so it gets a new list.
            if (menu.ItemsSource != null)
            {
                var items = menu.ItemsSource.Cast<object>().Where(item => !IsAreaEntry(item)).ToList();
                items.Add(line);
                items.Add(entry);
                menu.ItemsSource = items;
                return;
            }

            foreach (var old in menu.Items.Where(IsAreaEntry).ToList())
            {
                menu.Items.Remove(old);
            }

            menu.Items.Add(line);
            menu.Items.Add(entry);
        }

        private static bool IsAreaEntry(object? item) => item is MenuItem row && row.GetValue(IsAreaEntryProperty);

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
            var grid = new SplitGrid(new Grid(), CreateEdge());
            grid.Grid.Children.Add(grid.Edge);
            grid.Edge.DragCompleted += (s, e) => WriteRatio(split, grid);
            grid.Edge.AddHandler(PointerPressedEvent, (s, e) => OnEdgePressed(split, grid.Edge, e), RoutingStrategies.Tunnel);
            grids[split] = grid;
            split.PropertyChanged += OnSplitChanged;
            LayOutCells(split, grid);
            PlaceCell(split, grid, AreaSide.First);
            PlaceCell(split, grid, AreaSide.Second);
            return grid.Grid;
        }

        // A right press opens the Area Options. It is handled, so the edge does not start a drag.
        private void OnEdgePressed(AreaSplit split, GridSplitter edge, PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(edge).Properties.IsRightButtonPressed)
            {
                return;
            }

            if (Tree == null)
            {
                return;
            }

            OpenMenu(edge, AreaOptionsMenu.BuildForEdge(this, split, edge));
            e.Handled = true;
        }

        private static GridSplitter CreateEdge()
        {
            var edge = new GridSplitter { ResizeBehavior = GridResizeBehavior.PreviousAndNext };
            edge.Classes.Add(EdgeClass);
            edge.Bind(ThemeProperty, edge.GetResourceObservable(EdgeThemeKey));
            return edge;
        }

        // The Grid has a cell for each child and the edge in the middle. The edge takes only the room that its overlap leaves.
        private void LayOutCells(AreaSplit split, SplitGrid grid)
        {
            grid.Grid.ColumnDefinitions.Clear();
            grid.Grid.RowDefinitions.Clear();
            for (var cell = FirstCell; cell <= SecondCell; cell++)
            {
                if (split.Direction == SplitDirection.Horizontal)
                {
                    grid.Grid.ColumnDefinitions.Add(CreateColumn(grid, cell));
                }
                else
                {
                    grid.Grid.RowDefinitions.Add(CreateRow(grid, cell));
                }
            }

            ApplyRatio(split, grid);
            TurnEdge(split, grid.Edge);
            PositionCell(split, grid.CellAt(AreaSide.First), AreaSide.First);
            PositionCell(split, grid.CellAt(AreaSide.Second), AreaSide.Second);
        }

        private static ColumnDefinition CreateColumn(SplitGrid grid, int cell)
        {
            if (cell == EdgeCell)
            {
                return new ColumnDefinition(GridLength.Auto);
            }

            var column = new ColumnDefinition();
            column.Bind(ColumnDefinition.MinWidthProperty, grid.Grid.GetResourceObservable(AreaMinSizeKey));
            return column;
        }

        private static RowDefinition CreateRow(SplitGrid grid, int cell)
        {
            if (cell == EdgeCell)
            {
                return new RowDefinition(GridLength.Auto);
            }

            var row = new RowDefinition();
            row.Bind(RowDefinition.MinHeightProperty, grid.Grid.GetResourceObservable(AreaMinSizeKey));
            return row;
        }

        private static void TurnEdge(AreaSplit split, GridSplitter edge)
        {
            if (split.Direction == SplitDirection.Horizontal)
            {
                edge.ClearValue(HeightProperty);
                edge.Bind(WidthProperty, edge.GetResourceObservable(EdgeSizeKey));
                edge.Bind(MarginProperty, edge.GetResourceObservable(EdgeColumnOverlapKey));
                edge.ResizeDirection = GridResizeDirection.Columns;
            }
            else
            {
                edge.ClearValue(WidthProperty);
                edge.Bind(HeightProperty, edge.GetResourceObservable(EdgeSizeKey));
                edge.Bind(MarginProperty, edge.GetResourceObservable(EdgeRowOverlapKey));
                edge.ResizeDirection = GridResizeDirection.Rows;
            }

            SetCell(edge, split.Direction, EdgeCell);
        }

        // Puts the control in the column of the cell when the direction is Horizontal, else in the row of the cell.
        private static void SetCell(Control view, SplitDirection direction, int cell)
        {
            if (direction == SplitDirection.Horizontal)
            {
                Grid.SetColumn(view, cell);
                Grid.SetRow(view, FirstCell);
            }
            else
            {
                Grid.SetColumn(view, FirstCell);
                Grid.SetRow(view, cell);
            }
        }

        private static void ApplyRatio(AreaSplit split, SplitGrid grid)
        {
            var first = AreaSplitShare.FirstLength(split.Ratio);
            var second = AreaSplitShare.SecondLength(split.Ratio);
            if (split.Direction == SplitDirection.Horizontal)
            {
                grid.Grid.ColumnDefinitions[FirstCell].Width = first;
                grid.Grid.ColumnDefinitions[SecondCell].Width = second;
            }
            else
            {
                grid.Grid.RowDefinitions[FirstCell].Height = first;
                grid.Grid.RowDefinitions[SecondCell].Height = second;
            }
        }

        // The splitter leaves the sizes of the two cells as star lengths. Their share is the new ratio.
        private static void WriteRatio(AreaSplit split, SplitGrid grid)
        {
            double first;
            double second;
            if (split.Direction == SplitDirection.Horizontal)
            {
                first = grid.Grid.ColumnDefinitions[FirstCell].Width.Value;
                second = grid.Grid.ColumnDefinitions[SecondCell].Width.Value;
            }
            else
            {
                first = grid.Grid.RowDefinitions[FirstCell].Height.Value;
                second = grid.Grid.RowDefinitions[SecondCell].Height.Value;
            }

            var ratio = AreaSplitShare.RatioOf(first, second);
            if (ratio == null)
            {
                return;
            }

            // An equal ratio raises no change, so the cells take the star lengths here.
            if (split.Ratio == ratio.Value)
            {
                ApplyRatio(split, grid);
                return;
            }

            split.Ratio = ratio.Value;
        }

        // Puts the control of the child in the cell. A control that already is in the Grid only changes its cell, so a swap keeps both controls.
        // Else the old control of the cell leaves the Grid.
        private void PlaceCell(AreaSplit split, SplitGrid grid, AreaSide side)
        {
            var child = split.ChildAt(side);
            var view = ShownViewOf(child);
            if (view == null || view.Parent != grid.Grid)
            {
                var old = grid.CellAt(side);
                if (old != null && old.Parent == grid.Grid)
                {
                    grid.Grid.Children.Remove(old);
                }

                view = ViewOf(child);

                // The edge stays the last child, so it lies over the cells.
                grid.Grid.Children.Insert(0, view);
            }

            PositionCell(split, view, side);
            grid.SetCellAt(side, view);
        }

        private static void PositionCell(AreaSplit split, Control? view, AreaSide side)
        {
            if (view == null)
            {
                return;
            }

            var cell = FirstCell;
            if (side == AreaSide.Second)
            {
                cell = SecondCell;
            }

            SetCell(view, split.Direction, cell);
        }

        private void Detach(Control view)
        {
            if (view.Parent is Panel panel)
            {
                panel.Children.Remove(view);
            }
            else if (view.Parent == this)
            {
                Child = null;
            }
        }

        private void RebuildLeafContents()
        {
            foreach (var pair in hosts)
            {
                pair.Value.Child = BuildContent(pair.Key);
            }
        }

        private void SetLeafContexts()
        {
            foreach (var host in hosts.Values)
            {
                SetContext(host, LeafContext);
            }
        }

        private void Prune()
        {
            if (Tree == null)
            {
                return;
            }

            var live = new HashSet<AreaNode>(Tree.Nodes());
            foreach (var leaf in hosts.Keys.Where(leaf => !live.Contains(leaf)).ToList())
            {
                hosts.Remove(leaf);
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
        }

        private void ForgetAll()
        {
            foreach (var split in grids.Keys)
            {
                split.PropertyChanged -= OnSplitChanged;
            }

            hosts.Clear();
            grids.Clear();
            Child = null;
            AreaUnderPointer = null;
        }

        // The Grid of one split, its edge and the control in each of its two cells.
        private sealed class SplitGrid
        {
            private Control? first;
            private Control? second;

            public SplitGrid(Grid grid, GridSplitter edge)
            {
                Grid = grid;
                Edge = edge;
            }

            public Grid Grid { get; }

            public GridSplitter Edge { get; }

            public Control? CellAt(AreaSide side)
            {
                if (side == AreaSide.First)
                {
                    return first;
                }

                return second;
            }

            public void SetCellAt(AreaSide side, Control view)
            {
                if (side == AreaSide.First)
                {
                    first = view;
                }
                else
                {
                    second = view;
                }
            }
        }
    }
}
