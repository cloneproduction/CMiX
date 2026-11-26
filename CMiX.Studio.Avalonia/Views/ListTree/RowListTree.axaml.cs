// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.ViewModels.ListTree;
using CMiX.Studio.Avalonia.ViewModels.Tree;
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

        public static readonly StyledProperty<Thickness> IndentMarginProperty =
            AvaloniaProperty.Register<RowListTree, Thickness>(nameof(IndentMargin));

        public static readonly StyledProperty<IBrush?> IconForegroundProperty =
            AvaloniaProperty.Register<RowListTree, IBrush?>(nameof(IconForeground));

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

        public Thickness IndentMargin
        {
            get => GetValue(IndentMarginProperty);
            private set => SetValue(IndentMarginProperty, value);
        }

        public IBrush? IconForeground
        {
            get => GetValue(IconForegroundProperty);
            set => SetValue(IconForegroundProperty, value);
        }

        internal Control IconHit => kindIcon;

        internal Control ChevronHit => chevronCell;

        internal TogglesRow Toggles => toggles;

        internal Border Band => band;

        internal Border FlashSurface => flash;

        // The name box of an item, the text of a group.
        internal Control NameText =>nameBox.IsVisible ? nameBox : groupName;

        internal void StartRename() => nameBox.IsEditing = true;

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
        }

        private void ShowPlace(ListTreePlace? place)
        {
            IndentMargin = new Thickness(place?.Indent ?? 0, 0, 0, 0);
            PseudoClasses.Set(CardClass, place?.CanToggle == true);
        }

        // A control that takes another row does not turn its chevron from the state of the row before.
        private void ShowOpenStateAtOnce()
        {
            var turn = chevron.Transitions;
            chevron.Transitions = null;
            chevron.Transitions = turn;
        }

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

        internal RowHeaderPart PressPartOf(object? source)
        {
            if (source is not Visual visual)
                return RowHeaderPart.Empty;

            if (IsIn(visual, toggles))
                return RowHeaderPart.Toggle;

            if (IsIn(visual, iconsHit))
                return IconPartOf(visual);

            if (ReferenceEquals(visual, groupName) || nameBox.IsOnText(visual))
                return RowHeaderPart.Name;

            return RowHeaderPart.Empty;
        }

        // An item has nothing to open, so its icons are a part of the empty area.
        private RowHeaderPart IconPartOf(Visual visual)
        {
            if (Place is not { CanToggle: true })
                return RowHeaderPart.Empty;

            if (IsIn(visual, chevronCell))
                return RowHeaderPart.Disclosure;

            return RowHeaderPart.KindIcon;
        }

        private static bool IsIn(Visual visual, Visual part) => ReferenceEquals(visual, part) || part.IsVisualAncestorOf(visual);

        // Avalonia sends the second click of a double click as a double tap, so the row takes both. A Ctrl or Shift click on the empty area only changes the selection.
        private void OnRowTapped(object? sender, TappedEventArgs e)
        {
            var part = PressPartOf(e.Source);
            if (!RowPressRules.ClickOpensAndCloses(part))
                return;

            if (part == RowHeaderPart.Empty && (e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Shift)))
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
