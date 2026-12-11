// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Tree.Input.Drag;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Entries;
using CMiX.UI.Themes;

namespace CMiX.Studio.Avalonia.Views.Tree
{
    public partial class EntryTree : UserControl
    {
        public const string CardClass = ":card";
        public const string SelectedClass = ":selected";
        public const string DropTargetClass = ":droptarget";
        public const string DimmedClass = ":dimmed";
        public const string DraggedClass = ":dragged";
        public const string FlashClass = ":flash";

        public static EntryTree? Of(object? source) => (source as Visual)?.FindAncestorOfType<EntryTree>(includeSelf: true);

        public static readonly StyledProperty<TreePlace?> PlaceProperty =
            AvaloniaProperty.Register<EntryTree, TreePlace?>(nameof(Place));

        public static readonly StyledProperty<string?> IconKeyProperty =
            AvaloniaProperty.Register<EntryTree, string?>(nameof(IconKey));

        // TreeEntryBrush reads IsSelected and ItemCount.
        public static readonly StyledProperty<bool> IsSelectedProperty =
            AvaloniaProperty.Register<EntryTree, bool>(nameof(IsSelected));

        public static readonly StyledProperty<int> ItemCountProperty =
            AvaloniaProperty.Register<EntryTree, int>(nameof(ItemCount));

        public static readonly StyledProperty<Thickness> IndentPaddingProperty =
            AvaloniaProperty.Register<EntryTree, Thickness>(nameof(IndentPadding));

        public static readonly StyledProperty<IBrush?> IconForegroundProperty =
            AvaloniaProperty.Register<EntryTree, IBrush?>(nameof(IconForeground));

        public EntryTree()
        {
            InitializeComponent();
            Tapped += OnEntryTapped;
            DoubleTapped += OnEntryDoubleTapped;
        }

        public TreePlace? Place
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

        // The parts of the content exist after the first layout.
        internal Control IconHit => content.KindIcon!;

        internal Control ChevronHit => content.DisclosureCell!;

        internal TogglesRow Toggles => toggles;

        internal Border Band => band;

        // The box of the entry, inside the half gaps above and below it.
        internal Panel Box => box;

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
                if (change.GetOldValue<TreePlace?>()?.Key != Place?.Key)
                    ShowOpenStateAtOnce();
            }
            else if (change.Property == IsSelectedProperty)
                PseudoClasses.Set(SelectedClass, IsSelected);
        }

        private void ShowPlace(TreePlace? place)
        {
            IndentPadding = new Thickness(place?.Indent ?? 0, 0, 0, 0);
            PseudoClasses.Set(CardClass, place?.CanToggle == true);
        }

        private void ShowOpenStateAtOnce() => content.ShowOpenStateAtOnce();

        public void ShowMarks(TreeMarks marks)
        {
            var node = DataContext as TreeNode;
            IsSelected = marks.IsSelected(node);
            PseudoClasses.Set(DropTargetClass, marks.IsDropTarget(node));
            EntryState.SetIsHidden(content, marks.IsHidden(node));
        }

        public void ShowLight(TreeEntryLight light)
        {
            PseudoClasses.Set(DimmedClass, light == TreeEntryLight.Dimmed);
            PseudoClasses.Set(DraggedClass, light == TreeEntryLight.Dragged);
        }

        // A dropped entry flashes once in the accent colour.
        public void Flash()
        {
            PseudoClasses.Set(FlashClass, true);
            DispatcherTimer.RunOnce(StopFlash, ThemeMotion.FlashDuration);
        }

        public void StopFlash() => PseudoClasses.Set(FlashClass, false);

        internal EntryPart PressPartOf(object? source) => content.PartOf(source);

        // A click on the disclosure opens or closes the entry.
        // Avalonia sends the second click of a double click as a double tap and not as a tap, so a double click on the disclosure opens or closes the entry once.
        private void OnEntryTapped(object? sender, TappedEventArgs e)
        {
            if (!EntryPressRules.ClickOpensAndCloses(PressPartOf(e.Source)))
                return;

            ToggleCard();
            e.Handled = true;
        }

        // A double click on the kind icon or on the empty area opens or closes the entry.
        // A Ctrl or Shift double click on the empty area only changes the selection.
        private void OnEntryDoubleTapped(object? sender, TappedEventArgs e)
        {
            var part = PressPartOf(e.Source);
            if (!EntryPressRules.DoubleClickOpensAndCloses(part))
                return;

            if (part == EntryPart.Empty && TreeEntryDrag.ChangesTheSelection(e.KeyModifiers))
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
