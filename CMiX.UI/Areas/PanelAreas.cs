// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;
using CMiX.UI.Areas.Layout;
using CMiX.UI.Areas.Menus;
using CMiX.UI.Modes;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.UI.Areas
{
    // The view of a tree of areas. Each area has a host that shows the LeafTemplate, and each split has an edge. AreaLayout gives their bounds.
    // A host stays a child of the panel until its area leaves the tree.
    public class PanelAreas : Panel
    {
        public static readonly StyledProperty<AreaTree?> TreeProperty =
            AvaloniaProperty.Register<PanelAreas, AreaTree?>(nameof(Tree));

        public static readonly StyledProperty<IDataTemplate?> LeafTemplateProperty =
            AvaloniaProperty.Register<PanelAreas, IDataTemplate?>(nameof(LeafTemplate));

        public static readonly StyledProperty<KeyGesture?> MaximizeGestureProperty =
            AvaloniaProperty.Register<PanelAreas, KeyGesture?>(nameof(MaximizeGesture));

        public static readonly StyledProperty<double> EdgeSizeProperty =
            AvaloniaProperty.Register<PanelAreas, double>(nameof(EdgeSize));

        private const string SplitterIndicatorSizeKey = "SplitterIndicatorSize";
        private const string SplitLineBrushKey = "OutlineWidgetHoverBrush";
        internal const string SplitHighlightBrushKey = "EntryHoverBrush";
        private const string SplitHighlightCornerRadiusKey = "CornerRadiusAll";

        private static readonly StyledProperty<double> SplitterIndicatorSizeTokenProperty =
            AvaloniaProperty.Register<PanelAreas, double>("SplitterIndicatorSizeToken");

        private readonly Dictionary<AreaNode, Control> views = new();
        private readonly AreaMenuOpener menus = new();
        private readonly Border splitLine = new();
        private readonly Border splitHighlight = new();
        private AreaLayout layout;
        private Point? lastPointer;
        private AreaSplitMode? splitMode;
        private PressEndsMode? splitPress;

        static PanelAreas()
        {
            AffectsArrange<PanelAreas>(EdgeSizeProperty, SplitterIndicatorSizeTokenProperty);
            PointerMovedEvent.AddClassHandler<PanelAreas>((panel, e) => panel.FollowPointer(e), RoutingStrategies.Tunnel, handledEventsToo: true);
        }

        public PanelAreas()
        {
            layout = new AreaLayout(0, 1, LeastHeightOfContent);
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

        // The gesture of ToggleMaximizeCommand. The Area menu shows it on its entry.
        public KeyGesture? MaximizeGesture
        {
            get => GetValue(MaximizeGestureProperty);
            set => SetValue(MaximizeGestureProperty, value);
        }

        // The gap between two areas. The edge fills it.
        public double EdgeSize
        {
            get => GetValue(EdgeSizeProperty);
            set => SetValue(EdgeSizeProperty, value);
        }

        // The leaf whose host the pointer entered last.
        public AreaLeaf? AreaUnderPointer { get; private set; }

        // Restores the tree when an area is maximized. Else maximizes the area under the pointer.
        public ICommand ToggleMaximizeCommand { get; }

        // The host of the leaf, or null when the leaf is not in the tree.
        public Border? HostOf(AreaLeaf leaf) => views.GetValueOrDefault(leaf) as Border;

        // The open Area menu of a host or an edge, or null when it shows none.
        internal ContextMenu? OpenMenuOf(Control owner) => menus.OpenMenuOf(owner);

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
            if (HostOf(area) is not { } host)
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
        private void FollowPointer(PointerEventArgs e)
        {
            lastPointer = e.GetPosition(this);
            splitMode?.MoveToAreaAt(lastPointer.Value);
        }

        // The maximized area alone, or every area of the tree.
        internal IEnumerable<AreaLeaf> LeavesShown()
        {
            if (Tree == null)
            {
                return Array.Empty<AreaLeaf>();
            }

            return Tree.Leaves().Where(IsShown);
        }

        // The edge of the split, or null when the split is not in the tree.
        internal GridSplitterEdge? EdgeOf(AreaSplit split) => views.GetValueOrDefault(split) as GridSplitterEdge;

        internal double LeastHeightOf(AreaNode node) => layout.LeastHeightOf(node);

        // The maximized area fills the panel.
        internal Rect BoundsOf(AreaNode node)
        {
            if (node == Tree?.Maximized)
            {
                return new Rect(Bounds.Size);
            }

            return layout.BoundsOf(node);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == TreeProperty && this.GetVisualRoot() != null)
            {
                Unwatch(change.GetOldValue<AreaTree?>());
                Watch();
            }
            else if (change.Property == LeafTemplateProperty)
            {
                foreach (var host in views.Values.OfType<Border>())
                {
                    host.Child = BuildContent((AreaLeaf)host.DataContext!);
                }
            }
        }

        // The views stay through a detach. A change of the tree while the panel was detached shows now.
        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Prepare();
            Watch();
        }

        // The tree keeps no reference to a detached panel, so a closed window does not stay alive.
        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            splitMode?.CancelMode();
            Unwatch(Tree);
        }

        // When a leaf is maximized, its host gives the size.
        protected override Size MeasureOverride(Size availableSize)
        {
            if (Tree?.Maximized is not { } maximized || HostOf(maximized) is not { } host)
            {
                return default;
            }

            host.Measure(availableSize);
            return host.DesiredSize;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var room = new Rect(finalSize);
            layout = new AreaLayout(EdgeSize, LayoutHelper.GetLayoutScale(this), LeastHeightOfContent);
            if (Tree != null)
            {
                layout.Place(Tree.Root, room);
            }

            foreach (var (node, view) in views)
            {
                var bounds = layout.BoundsOf(node);
                if (node == Tree?.Maximized)
                {
                    bounds = room;
                }

                view.Measure(bounds.Size);
                view.Arrange(bounds);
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

        // The split highlight, the split line and their tokens come at the first attach, because a constructor only assigns fields.
        // They are the last two children, so they lie over the areas and the edges.
        private void Prepare()
        {
            if (splitLine.Parent != null)
            {
                return;
            }

            splitHighlight.IsVisible = false;
            splitHighlight.IsHitTestVisible = false;
            Children.Add(splitHighlight);
            splitLine.IsVisible = false;
            splitLine.IsHitTestVisible = false;
            Children.Add(splitLine);
            this.Bind(SplitterIndicatorSizeTokenProperty, this.GetResourceObservable(SplitterIndicatorSizeKey));
            splitLine.Bind(Border.BackgroundProperty, this.GetResourceObservable(SplitLineBrushKey));
            splitHighlight.Bind(Border.BackgroundProperty, this.GetResourceObservable(SplitHighlightBrushKey));
            splitHighlight.Bind(Border.CornerRadiusProperty, this.GetResourceObservable(SplitHighlightCornerRadiusKey));
        }

        private void Watch()
        {
            if (Tree != null)
            {
                Tree.Changed += OnTreeChanged;
                Tree.PropertyChanged += OnTreeChanged;
            }

            ShowTree();
        }

        private void Unwatch(AreaTree? tree)
        {
            if (tree != null)
            {
                tree.Changed -= OnTreeChanged;
                tree.PropertyChanged -= OnTreeChanged;
            }
        }

        private void OnTreeChanged(object? sender, EventArgs e) => ShowTree();

        // Makes the children of the panel the views of the nodes of the tree. The split highlight and the split line stay the last children.
        private void ShowTree()
        {
            var nodes = NodesInOrder();
            foreach (var gone in views.Keys.Except(nodes).ToList())
            {
                Children.Remove(views[gone]);
                views.Remove(gone);
            }

            var hadFocus = IsKeyboardFocusWithin;
            for (var i = 0; i < nodes.Count; i++)
            {
                ShowNode(nodes[i], i);
            }

            if (hadFocus)
            {
                KeepFocusInMaximized();
            }

            ForgetAreasNotIn(nodes);
            InvalidateMeasure();
            InvalidateArrange();
        }

        // The areas come in reading order, so the Tab key follows the screen. The edges come after them, so an edge lies over a content that is wider than its area.
        private List<AreaNode> NodesInOrder()
        {
            if (Tree == null)
            {
                return new List<AreaNode>();
            }

            return Tree.Nodes().OrderBy(node => node is AreaSplit).ToList();
        }

        private void ShowNode(AreaNode node, int index)
        {
            if (!views.TryGetValue(node, out var view))
            {
                view = CreateView(node);
                views[node] = view;
                Children.Insert(index, view);
            }
            else if (Children.IndexOf(view) != index)
            {
                Children.Move(Children.IndexOf(view), index);
            }

            if (node is AreaSplit split)
            {
                EdgeOf(split)?.Turn(split.Direction);
            }

            view.IsVisible = IsShown(node);
        }

        private void ForgetAreasNotIn(List<AreaNode> nodes)
        {
            if (AreaUnderPointer != null && !nodes.Contains(AreaUnderPointer))
            {
                AreaUnderPointer = null;
            }

            if (splitMode != null && !nodes.Contains(splitMode.Area))
            {
                splitMode.CancelMode();
            }
        }

        private bool IsShown(AreaNode node) => Tree?.Maximized == null || node == Tree.Maximized;

        private Control CreateView(AreaNode node)
        {
            if (node is AreaSplit split)
            {
                return CreateEdge(split);
            }

            return CreateHost((AreaLeaf)node);
        }

        private GridSplitterEdge CreateEdge(AreaSplit split)
        {
            var edge = new GridSplitterEdge();
            edge.DragDelta += (_, e) => Drag(split, e.Vector);
            menus.Attach(edge, () => MenuArea.EdgeEntries(this, split));
            return edge;
        }

        private Border CreateHost(AreaLeaf leaf)
        {
            var host = new Border { DataContext = leaf, Child = BuildContent(leaf) };
            host.PointerEntered += (_, _) => AreaUnderPointer = leaf;
            menus.Attach(host, () => MenuArea.AreaEntries(this, leaf));
            menus.AttachToMenusIn(host, () => MenuArea.AreaEntries(this, leaf));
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

        private void Drag(AreaSplit split, Vector distance)
        {
            var ratio = layout.RatioAt(split, layout.BoundsOf(split).Position + distance);
            if (AreaSplitShare.IsShare(ratio))
            {
                split.Ratio = ratio;
            }
        }

        private double LeastHeightOfContent(AreaLeaf leaf)
        {
            if (HostOf(leaf)?.Child is not { } content)
            {
                return 0;
            }

            return AreaLeastHeight.GetValue(content);
        }

        private void ToggleMaximize()
        {
            if (Tree != null && (Tree.Maximized ?? AreaUnderPointer) is { } area)
            {
                Tree.ToggleMaximizeArea(area);
            }
        }

        // A hidden control loses the focus. The focus goes to the first control of the maximized host that can take it.
        private void KeepFocusInMaximized()
        {
            if (Tree?.Maximized is not { } maximized || HostOf(maximized) is not { IsKeyboardFocusWithin: false } host)
            {
                return;
            }

            var target = host.GetSelfAndVisualDescendants().OfType<InputElement>()
                .FirstOrDefault(element => element.Focusable && element.IsEffectivelyEnabled && element.IsEffectivelyVisible);
            target?.Focus();
        }
    }
}
