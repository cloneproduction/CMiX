// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Behaviors.ListTree;
using CMiX.Studio.Avalonia.ViewModels.ListTree;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Controls.String;
using CMiX.UI.Panels;
using CMiX.UI.Rows;
using CMiX.UI.Themes;

namespace CMiX.Studio.Avalonia.Views
{
    public partial class RowListTree : UserControl
    {
        public const string CardClass = ":card";
        public const string SelectedClass = ":selected";
        public const string HiddenClass = ":hiddenrow";
        public const string DropTargetClass = ":droptarget";
        public const string DimmedClass = ":dimmed";
        public const string DraggedClass = ":dragged";
        public const string FlashClass = ":flash";
        public const string OutlineThicknessKey = "OutlineThickness";

        public static RowListTree? Of(object? source) => (source as Visual)?.FindAncestorOfType<RowListTree>(includeSelf: true);

        public static readonly StyledProperty<ListTreePlace?> PlaceProperty =
            AvaloniaProperty.Register<RowListTree, ListTreePlace?>(nameof(Place));

        public static readonly StyledProperty<string?> IconKeyProperty =
            AvaloniaProperty.Register<RowListTree, string?>(nameof(IconKey));

        // TreeRowBrush reads IsSelected and ItemCount.
        public static readonly StyledProperty<bool> IsSelectedProperty =
            AvaloniaProperty.Register<RowListTree, bool>(nameof(IsSelected));

        public static readonly StyledProperty<int> ItemCountProperty =
            AvaloniaProperty.Register<RowListTree, int>(nameof(ItemCount));

        public static readonly StyledProperty<Thickness> IndentPaddingProperty =
            AvaloniaProperty.Register<RowListTree, Thickness>(nameof(IndentPadding));

        public static readonly StyledProperty<IBrush?> IconForegroundProperty =
            AvaloniaProperty.Register<RowListTree, IBrush?>(nameof(IconForeground));

        public static readonly StyledProperty<Thickness> LineAboveMarginProperty =
            AvaloniaProperty.Register<RowListTree, Thickness>(nameof(LineAboveMargin));

        public static readonly StyledProperty<Thickness> OutlineEdgesProperty =
            AvaloniaProperty.Register<RowListTree, Thickness>(nameof(OutlineEdges));

        public RowListTree()
        {
            InitializeComponent();
            Tapped += OnRowTapped;
            DoubleTapped += OnRowTapped;
        }

        public ListTreePlace? Place
        {
            get => GetValue(PlaceProperty);
            set => SetValue(PlaceProperty, value);
        }

        public string? IconKey
        {
            get => GetValue(IconKeyProperty);
            set => SetValue(IconKeyProperty, value);
        }

        public bool IsSelected
        {
            get => GetValue(IsSelectedProperty);
            set => SetValue(IsSelectedProperty, value);
        }

        public int ItemCount
        {
            get => GetValue(ItemCountProperty);
            set => SetValue(ItemCountProperty, value);
        }

        public Thickness IndentPadding
        {
            get => GetValue(IndentPaddingProperty);
            private set => SetValue(IndentPaddingProperty, value);
        }

        public IBrush? IconForeground
        {
            get => GetValue(IconForegroundProperty);
            set => SetValue(IconForegroundProperty, value);
        }

        // A row with no top edge shares the line of the row above: its frames go up over that line.
        public Thickness LineAboveMargin
        {
            get => GetValue(LineAboveMarginProperty);
            private set => SetValue(LineAboveMarginProperty, value);
        }

        // The rows do not overlap: a row after the first has no top edge and shares the line of the row above.
        public Thickness OutlineEdges
        {
            get => GetValue(OutlineEdgesProperty);
            private set => SetValue(OutlineEdgesProperty, value);
        }

        // The parts of the content exist after the first layout.
        internal Control IconHit => content.KindIcon!;

        internal Control ChevronHit => content.DisclosureCell!;

        internal TogglesRow Toggles => toggles;

        internal Border Band => band;

        internal Control IndentedContent => content;

        internal Border FlashSurface => flash;

        internal TextBoxEditable NameText => content.NameBox!;

        internal void StartRename() => content.StartRename();

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == PlaceProperty)
            {
                ShowPlace(Place);
                if (change.GetOldValue<ListTreePlace?>()?.Key != Place?.Key)
                    ShowOpenStateAtOnce();
            }
            else if (change.Property == IsSelectedProperty)
                PseudoClasses.Set(SelectedClass, IsSelected);
            else if (change.Property == PositionedControl.PositionProperty)
                ShowPosition(PositionedControl.GetPosition(this));
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            ShowPosition(PositionedControl.GetPosition(this));
        }

        private void ShowPosition(ControlPosition position)
        {
            var line = Line();
            LineAboveMargin = default;
            OutlineEdges = new Thickness(line);
            if (position is ControlPosition.Middle or ControlPosition.Bottom)
            {
                LineAboveMargin = new Thickness(0, -line, 0, 0);
                OutlineEdges = new Thickness(line, 0, line, line);
            }
        }

        private static double Line()
        {
            if (Application.Current?.TryFindResource(OutlineThicknessKey, out var value) != true || value is not Thickness outline)
                return 0;
            return outline.Top;
        }

        private void ShowPlace(ListTreePlace? place)
        {
            IndentPadding = new Thickness(place?.Indent ?? 0, 0, 0, 0);
            PseudoClasses.Set(CardClass, place?.CanToggle == true);
        }

        private void ShowOpenStateAtOnce() => content.ShowOpenStateAtOnce();

        public void ShowMarks(ListTreeMarks marks)
        {
            var node = DataContext as TreeNode;
            IsSelected = marks.IsSelected(node);
            PseudoClasses.Set(DropTargetClass, marks.IsDropTarget(node));
            PseudoClasses.Set(HiddenClass, marks.IsHidden(node));
        }

        public void ShowLight(ListTreeRowLight light)
        {
            PseudoClasses.Set(DimmedClass, light == ListTreeRowLight.Dimmed);
            PseudoClasses.Set(DraggedClass, light == ListTreeRowLight.Dragged);
        }

        // A dropped row flashes once in the accent colour.
        public void Flash()
        {
            PseudoClasses.Set(FlashClass, true);
            DispatcherTimer.RunOnce(StopFlash, Motion.FlashDuration);
        }

        public void StopFlash() => PseudoClasses.Set(FlashClass, false);

        internal RowPart PressPartOf(object? source) => content.PartOf(source);

        // Avalonia sends the second click of a double click as a double tap, so the row takes both. A Ctrl or Shift click on the empty area only changes the selection.
        private void OnRowTapped(object? sender, TappedEventArgs e)
        {
            var part = PressPartOf(e.Source);
            if (!RowPressRules.ClickOpensAndCloses(part))
                return;

            if (part == RowPart.Empty && ListTreeRowDrag.ChangesTheSelection(e.KeyModifiers))
                return;

            ToggleCard();
            e.Handled = true;
        }

        internal void ToggleCard()
        {
            if (Place is not { CanToggle: true } || DataContext is not TreeNode node)
                return;

            node.ToggleExpand();
        }
    }
}
