// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.UI.Rows;

namespace CMiX.UI.Controls.Collection
{
    // A panel that is an item of a list. It has a Title, a body (its Content) and the buttons of its header.
    // It knows nothing about the model: the application sets the properties. A theme chooses which
    // parts of the header exist, so a variant is a theme and not a switch. The default theme has
    // a body that collapses, the IsChecked toggle as an eye and a close button.
    // A press on the header follows RowPressRules, as a row of the tree.
    public class PanelItem : ContentControl
    {
        private Expander? _expander;
        private RowContent? _header;
        private RowPart? _pressedPart;

        static PanelItem()
        {
            PanelBackgroundProperty.Changed.AddClassHandler<PanelItem>((item, e) => item.UpdatePanelBackground());
            IsSelectedProperty.Changed.AddClassHandler<PanelItem>((item, e) => item.PseudoClasses.Set(":selected", item.IsSelected));
            Button.ClickEvent.AddClassHandler<PanelItem>((item, e) => item.OnClick(e));
            PointerPressedEvent.AddClassHandler<PanelItem>((item, e) => item.OnPointerPressedTunnel(e), RoutingStrategies.Tunnel, handledEventsToo: true);
            PointerReleasedEvent.AddClassHandler<PanelItem>((item, e) => item.OnPointerReleasedTunnel(e), RoutingStrategies.Tunnel, handledEventsToo: true);
            PointerReleasedEvent.AddClassHandler<PanelItem>((item, e) => item._pressedPart = null, RoutingStrategies.Bubble, handledEventsToo: true);
        }

        // ListPanelItem sets it from its SelectedItem. A selected item has the pseudo class :selected.
        public static readonly StyledProperty<bool> IsSelectedProperty =
            AvaloniaProperty.Register<PanelItem, bool>(nameof(IsSelected), false);

        public bool IsSelected
        {
            get => GetValue(IsSelectedProperty);
            set => SetValue(IsSelectedProperty, value);
        }

        // A click on the title or on the empty area of the header raises it. A list selects the item on it.
        public static readonly RoutedEvent<RoutedEventArgs> HeaderClickedEvent =
            RoutedEvent.Register<PanelItem, RoutedEventArgs>(nameof(HeaderClicked), RoutingStrategies.Bubble);

        public event EventHandler<RoutedEventArgs>? HeaderClicked
        {
            add => AddHandler(HeaderClickedEvent, value);
            remove => RemoveHandler(HeaderClickedEvent, value);
        }

        public static readonly StyledProperty<string> TitleProperty =
            AvaloniaProperty.Register<PanelItem, string>(nameof(Title), string.Empty, defaultBindingMode: BindingMode.TwoWay);

        public string Title
        {
            get => GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        // The kind icon before the title. No key hides the icon cell.
        public static readonly StyledProperty<string?> IconKeyProperty =
            AvaloniaProperty.Register<PanelItem, string?>(nameof(IconKey));

        public string? IconKey
        {
            get => GetValue(IconKeyProperty);
            set => SetValue(IconKeyProperty, value);
        }

        public static readonly StyledProperty<IBrush?> IconBrushProperty =
            AvaloniaProperty.Register<PanelItem, IBrush?>(nameof(IconBrush));

        public IBrush? IconBrush
        {
            get => GetValue(IconBrushProperty);
            set => SetValue(IconBrushProperty, value);
        }

        // The toggle in the header. The theme gives it a face and a meaning, for example visible or on.
        public static readonly StyledProperty<bool> IsCheckedProperty =
            AvaloniaProperty.Register<PanelItem, bool>(nameof(IsChecked), false, defaultBindingMode: BindingMode.TwoWay);

        public bool IsChecked
        {
            get => GetValue(IsCheckedProperty);
            set => SetValue(IsCheckedProperty, value);
        }

        // True while the list of the item is hidden. The header shows the hidden look, and IsChecked keeps the own state of the item.
        public static readonly StyledProperty<bool> IsListHiddenProperty =
            AvaloniaProperty.Register<PanelItem, bool>(nameof(IsListHidden));

        public bool IsListHidden
        {
            get => GetValue(IsListHiddenProperty);
            set => SetValue(IsListHiddenProperty, value);
        }

        // True lets the user rename the item in the name box of the header. False keeps the name read only.
        public static readonly StyledProperty<bool> IsNameEditableProperty =
            AvaloniaProperty.Register<PanelItem, bool>(nameof(IsNameEditable), false);

        public bool IsNameEditable
        {
            get => GetValue(IsNameEditableProperty);
            set => SetValue(IsNameEditableProperty, value);
        }

        // The buttons at the right end of the header. The default theme sets the eye and the close button.
        public static readonly StyledProperty<object?> TogglesProperty =
            AvaloniaProperty.Register<PanelItem, object?>(nameof(Toggles));

        public object? Toggles
        {
            get => GetValue(TogglesProperty);
            set => SetValue(TogglesProperty, value);
        }

        public static readonly StyledProperty<bool> IsExpandedProperty =
            AvaloniaProperty.Register<PanelItem, bool>(nameof(IsExpanded), false, defaultBindingMode: BindingMode.TwoWay);

        public bool IsExpanded
        {
            get => GetValue(IsExpandedProperty);
            set => SetValue(IsExpandedProperty, value);
        }

        public static readonly StyledProperty<ICommand?> CloseCommandProperty =
            AvaloniaProperty.Register<PanelItem, ICommand?>(nameof(CloseCommand));

        public ICommand? CloseCommand
        {
            get => GetValue(CloseCommandProperty);
            set => SetValue(CloseCommandProperty, value);
        }

        public static readonly StyledProperty<object?> CloseCommandParameterProperty =
            AvaloniaProperty.Register<PanelItem, object?>(nameof(CloseCommandParameter));

        public object? CloseCommandParameter
        {
            get => GetValue(CloseCommandParameterProperty);
            set => SetValue(CloseCommandParameterProperty, value);
        }

        // True from a press on the title or the empty area of the header to the release. ListBoxReorder moves the item only then.
        public static readonly StyledProperty<bool> DragHandleIsPressedProperty =
            AvaloniaProperty.Register<PanelItem, bool>(nameof(DragHandleIsPressed), false, defaultBindingMode: BindingMode.TwoWay);

        public bool DragHandleIsPressed
        {
            get => GetValue(DragHandleIsPressedProperty);
            set => SetValue(DragHandleIsPressedProperty, value);
        }

        // The background of the body. When it is not set, the theme decides.
        public static readonly StyledProperty<IBrush?> PanelBackgroundProperty =
            AvaloniaProperty.Register<PanelItem, IBrush?>(nameof(PanelBackground));

        public IBrush? PanelBackground
        {
            get => GetValue(PanelBackgroundProperty);
            set => SetValue(PanelBackgroundProperty, value);
        }

        // True while the pointer is over the panel. The application can bind it one way to the model.
        public static readonly StyledProperty<bool> IsHoveredProperty =
            AvaloniaProperty.Register<PanelItem, bool>(nameof(IsHovered), false);

        public bool IsHovered
        {
            get => GetValue(IsHoveredProperty);
            private set => SetValue(IsHoveredProperty, value);
        }

        protected override void OnPointerEntered(PointerEventArgs e)
        {
            base.OnPointerEntered(e);
            IsHovered = true;
        }

        protected override void OnPointerExited(PointerEventArgs e)
        {
            base.OnPointerExited(e);
            IsHovered = false;
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            _expander = e.NameScope.Find<Expander>("PART_Expander");
            _header = e.NameScope.Find<RowContent>("PART_Header");
            UpdatePanelBackground();
        }

        // Only the header toggle of this item raises HeaderClicked. The buttons of the header and the items of the body do not.
        // A click on the triangle only opens and closes. A key on the header has no press, so it selects.
        private void OnClick(RoutedEventArgs e)
        {
            if (!IsHeaderToggle(e.Source))
                return;

            if (_pressedPart is { } part && !RowPressRules.ClickSelects(part))
                return;

            RaiseEvent(new RoutedEventArgs(HeaderClickedEvent, this));
        }

        // The ListBoxReorder of the list sees the press before the card.
        private void OnPointerPressedTunnel(PointerPressedEventArgs e)
        {
            _pressedPart = null;
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || HeaderToggleOf(e.Source) == null)
                return;

            var part = HeaderPartOf((Visual)e.Source!, e);
            _pressedPart = part;
            SetCurrentValue(DragHandleIsPressedProperty, RowPressRules.DragMoves(part));
        }

        // A click on the title selects and does not open or close, so the header toggle does not see the release.
        private void OnPointerReleasedTunnel(PointerReleasedEventArgs e)
        {
            if (e.InitialPressMouseButton != MouseButton.Left || _pressedPart is not { } part || HeaderToggleOf(e.Source) is not { } toggle)
                return;

            SetCurrentValue(DragHandleIsPressedProperty, false);
            var selectsOnly = part == RowPart.Name;
            if (!selectsOnly || e.Handled)
                return;

            _pressedPart = null;
            e.Handled = true;
            var isClick = toggle.IsPressed && new Rect(toggle.Bounds.Size).Contains(e.GetPosition(toggle));
            e.Pointer.Capture(null);
            if (isClick)
                RaiseEvent(new RoutedEventArgs(HeaderClickedEvent, this));
        }

        // The triangle is the toggle of the Expander, before the content of the header. The content names the other parts.
        private RowPart HeaderPartOf(Visual source, PointerEventArgs e)
        {
            if (_header == null)
                return RowPart.Empty;

            if (e.GetPosition(_header).X < 0)
                return RowPart.Disclosure;

            return _header.PartOf(source);
        }

        // True when the source is in the header of this item, and not in its body or in an item of its body.
        public bool IsInHeader(object? source) => HeaderToggleOf(source) != null;

        private bool IsHeaderToggle(object? source) =>
            _expander != null && source is ToggleButton toggle && ReferenceEquals(toggle.TemplatedParent, _expander);

        // The header toggle of this item, and not of an item in the body.
        private ToggleButton? HeaderToggleOf(object? source)
        {
            for (var visual = source as Visual; visual != null && !ReferenceEquals(visual, this); visual = visual.GetVisualParent())
            {
                if (IsHeaderToggle(visual))
                    return (ToggleButton)visual;
            }

            return null;
        }

        // A TemplateBinding would reset the theme background to null when no PanelBackground is set.
        private void UpdatePanelBackground()
        {
            if (_expander != null && PanelBackground != null)
                _expander.Background = PanelBackground;
        }
    }
}
