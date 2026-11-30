// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Threading;

namespace CMiX.UI.Areas
{
    // The view of a tree of areas. A split is a Grid with two cells. A leaf is a host that shows the LeafTemplate.
    // A change of the tree rebuilds only the part that changed. A leaf that stays keeps its host and its content.
    public class PanelAreas : Decorator
    {
        public const string AreaMinSizeKey = "AreaMinSize";

        public static readonly StyledProperty<AreaTree?> TreeProperty =
            AvaloniaProperty.Register<PanelAreas, AreaTree?>(nameof(Tree));

        public static readonly StyledProperty<IDataTemplate?> LeafTemplateProperty =
            AvaloniaProperty.Register<PanelAreas, IDataTemplate?>(nameof(LeafTemplate));

        public static readonly DirectProperty<PanelAreas, AreaLeaf?> AreaUnderPointerProperty =
            AvaloniaProperty.RegisterDirect<PanelAreas, AreaLeaf?>(nameof(AreaUnderPointer), o => o.AreaUnderPointer);

        private readonly Dictionary<AreaLeaf, Border> hosts = new();
        private readonly Dictionary<AreaSplit, SplitGrid> grids = new();
        private AreaLeaf? areaUnderPointer;
        private bool isPrunePosted;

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

        // The leaf whose host the pointer entered last.
        public AreaLeaf? AreaUnderPointer
        {
            get => areaUnderPointer;
            private set => SetAndRaise(AreaUnderPointerProperty, ref areaUnderPointer, value);
        }

        // The host of the leaf, or null when the leaf is not shown.
        public Border? HostOf(AreaLeaf leaf)
        {
            if (hosts.TryGetValue(leaf, out var host))
            {
                return host;
            }

            return null;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == TreeProperty)
            {
                ShowTree(change.GetOldValue<AreaTree?>(), change.GetNewValue<AreaTree?>());
            }
            else if (change.Property == LeafTemplateProperty)
            {
                RebuildLeafContents();
            }
        }

        private void ShowTree(AreaTree? oldTree, AreaTree? newTree)
        {
            if (oldTree != null)
            {
                oldTree.PropertyChanged -= OnTreeChanged;
            }

            ForgetAll();
            if (newTree == null)
            {
                return;
            }

            newTree.PropertyChanged += OnTreeChanged;
            Child = ViewOf(newTree.Root);
        }

        private void OnTreeChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(AreaTree.Root) || Tree == null)
            {
                return;
            }

            Child = ViewOf(Tree.Root);
            PostPrune();
        }

        private void OnSplitChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (sender is not AreaSplit split || !grids.TryGetValue(split, out var grid))
            {
                return;
            }

            if (e.PropertyName == nameof(AreaSplit.First))
            {
                PlaceCell(split, grid, AreaSide.First, ViewOf(split.First));
                PostPrune();
            }
            else if (e.PropertyName == nameof(AreaSplit.Second))
            {
                PlaceCell(split, grid, AreaSide.Second, ViewOf(split.Second));
                PostPrune();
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
            var host = new Border { DataContext = leaf, Child = BuildContent(leaf) };
            BindMinSize(host);
            host.PointerEntered += (s, e) => AreaUnderPointer = leaf;
            hosts[leaf] = host;
            return host;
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
            var grid = new SplitGrid(new Grid());
            BindMinSize(grid.Grid);
            grids[split] = grid;
            split.PropertyChanged += OnSplitChanged;
            LayOutCells(split, grid);
            PlaceCell(split, grid, AreaSide.First, ViewOf(split.First));
            PlaceCell(split, grid, AreaSide.Second, ViewOf(split.Second));
            return grid.Grid;
        }

        // The Grid has one cell for each child.
        private void LayOutCells(AreaSplit split, SplitGrid grid)
        {
            grid.Grid.ColumnDefinitions.Clear();
            grid.Grid.RowDefinitions.Clear();
            for (var cell = 0; cell < 2; cell++)
            {
                if (split.Direction == SplitDirection.Horizontal)
                {
                    var column = new ColumnDefinition();
                    column.Bind(ColumnDefinition.MinWidthProperty, grid.Grid.GetResourceObservable(AreaMinSizeKey));
                    grid.Grid.ColumnDefinitions.Add(column);
                }
                else
                {
                    var row = new RowDefinition();
                    row.Bind(RowDefinition.MinHeightProperty, grid.Grid.GetResourceObservable(AreaMinSizeKey));
                    grid.Grid.RowDefinitions.Add(row);
                }
            }

            ApplyRatio(split, grid);
            PositionCell(split, grid.First, AreaSide.First);
            PositionCell(split, grid.Second, AreaSide.Second);
        }

        private static void ApplyRatio(AreaSplit split, SplitGrid grid)
        {
            var first = AreaSplitShare.FirstLength(split.Ratio);
            var second = AreaSplitShare.SecondLength(split.Ratio);
            if (split.Direction == SplitDirection.Horizontal)
            {
                grid.Grid.ColumnDefinitions[0].Width = first;
                grid.Grid.ColumnDefinitions[1].Width = second;
            }
            else
            {
                grid.Grid.RowDefinitions[0].Height = first;
                grid.Grid.RowDefinitions[1].Height = second;
            }
        }

        // The old control of the cell leaves the Grid, unless it now is in the other cell.
        private static void PlaceCell(AreaSplit split, SplitGrid grid, AreaSide side, Control view)
        {
            var old = grid.Second;
            var other = grid.First;
            if (side == AreaSide.First)
            {
                old = grid.First;
                other = grid.Second;
            }

            if (old != null && old != view && old != other && old.Parent == grid.Grid)
            {
                grid.Grid.Children.Remove(old);
            }

            PositionCell(split, view, side);
            grid.Grid.Children.Add(view);
            if (side == AreaSide.First)
            {
                grid.First = view;
            }
            else
            {
                grid.Second = view;
            }
        }

        private static void PositionCell(AreaSplit split, Control? view, AreaSide side)
        {
            if (view == null)
            {
                return;
            }

            var cell = 0;
            if (side == AreaSide.Second)
            {
                cell = 1;
            }

            if (split.Direction == SplitDirection.Horizontal)
            {
                Grid.SetColumn(view, cell);
                Grid.SetRow(view, 0);
            }
            else
            {
                Grid.SetColumn(view, 0);
                Grid.SetRow(view, cell);
            }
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

        private static void BindMinSize(Control view)
        {
            view.Bind(MinWidthProperty, view.GetResourceObservable(AreaMinSizeKey));
            view.Bind(MinHeightProperty, view.GetResourceObservable(AreaMinSizeKey));
        }

        private void RebuildLeafContents()
        {
            foreach (var pair in hosts)
            {
                pair.Value.Child = BuildContent(pair.Key);
            }
        }

        // A swap takes a child out of the tree for a moment, so the nodes that left are forgotten later.
        private void PostPrune()
        {
            if (isPrunePosted)
            {
                return;
            }

            isPrunePosted = true;
            Dispatcher.UIThread.Post(Prune, DispatcherPriority.Background);
        }

        private void Prune()
        {
            isPrunePosted = false;
            if (Tree == null)
            {
                return;
            }

            var live = new HashSet<AreaNode>();
            AddNodes(Tree.Root, live);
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

        private static void AddNodes(AreaNode node, HashSet<AreaNode> nodes)
        {
            nodes.Add(node);
            if (node is AreaSplit split)
            {
                AddNodes(split.First, nodes);
                AddNodes(split.Second, nodes);
            }
        }

        // The Grid of one split and the control in each of its two cells.
        private sealed class SplitGrid
        {
            public SplitGrid(Grid grid)
            {
                Grid = grid;
            }

            public Grid Grid { get; }

            public Control? First { get; set; }

            public Control? Second { get; set; }
        }
    }
}
