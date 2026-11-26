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

namespace CMiX.UI.Controls.Collection
{
    // A panel that is an item of a list. It has a Title, a body (its Content) and the buttons of its header.
    // It knows nothing about the model: the application sets the properties. A theme chooses which
    // parts of the header exist, so a variant is a theme and not a switch. The default theme has
    // a body that collapses, a Menu button with the item actions, the IsChecked toggle as an eye, and a drag from the name.
    // A selected item has an outline in OutlineBrush.
    public class PanelItem : ContentControl
    {
        private const string OutlineThicknessKey = "ListTreeDropOutlineThickness";
        private const string OutlineOffsetKey = "ListTreeDropOutlineOffset";

        private Expander? _expander;
        private Border? _selectedOutline;

        static PanelItem()
        {
            PanelBackgroundProperty.Changed.AddClassHandler<PanelItem>((item, e) => item.UpdatePanelBackground());
            IsSelectedProperty.Changed.AddClassHandler<PanelItem>((item, e) => item.PseudoClasses.Set(":selected", item.IsSelected));
            Button.ClickEvent.AddClassHandler<PanelItem>((item, e) => item.OnClick(e));
        }

        // ListPanelItem sets it from its SelectedItem. The theme draws the outline of a selected item.
        public static readonly StyledProperty<bool> IsSelectedProperty =
            AvaloniaProperty.Register<PanelItem, bool>(nameof(IsSelected), false);

        public bool IsSelected
        {
            get => GetValue(IsSelectedProperty);
            set => SetValue(IsSelectedProperty, value);
        }

        // The colour of the outline of a selected item.
        public static readonly StyledProperty<IBrush?> OutlineBrushProperty =
            AvaloniaProperty.Register<PanelItem, IBrush?>(nameof(OutlineBrush));

        public IBrush? OutlineBrush
        {
            get => GetValue(OutlineBrushProperty);
            set => SetValue(OutlineBrushProperty, value);
        }

        // A click on the header raises it. The click also opens or closes the body. A list selects the item on it.
        public static readonly RoutedEvent<RoutedEventArgs> HeaderClickedEvent =
            RoutedEvent.Register<PanelItem, RoutedEventArgs>(nameof(HeaderClicked), RoutingStrategies.Bubble);

        public event EventHandler<RoutedEventArgs>? HeaderClicked
        {
            add => AddHandler(HeaderClickedEvent, value);
            remove => RemoveHandler(HeaderClickedEvent, value);
        }

        public static readonly StyledProperty<string> TitleProperty =
            AvaloniaProperty.Register<PanelItem, string>(nameof(Title), string.Empty);

        public string Title
        {
            get => GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        // The toggle in the header. The theme gives it a face and a meaning, for example visible or on.
        public static readonly StyledProperty<bool> IsCheckedProperty =
            AvaloniaProperty.Register<PanelItem, bool>(nameof(IsChecked), false, defaultBindingMode: BindingMode.TwoWay);

        public bool IsChecked
        {
            get => GetValue(IsCheckedProperty);
            set => SetValue(IsCheckedProperty, value);
        }

        public static readonly StyledProperty<bool> IsExpandedProperty =
            AvaloniaProperty.Register<PanelItem, bool>(nameof(IsExpanded), false, defaultBindingMode: BindingMode.TwoWay);

        public bool IsExpanded
        {
            get => GetValue(IsExpandedProperty);
            set => SetValue(IsExpandedProperty, value);
        }

        // The commands of the menu in the header. Each one gets CommandParameter.
        public static readonly StyledProperty<ICommand?> DuplicateCommandProperty =
            AvaloniaProperty.Register<PanelItem, ICommand?>(nameof(DuplicateCommand));

        public ICommand? DuplicateCommand
        {
            get => GetValue(DuplicateCommandProperty);
            set => SetValue(DuplicateCommandProperty, value);
        }

        public static readonly StyledProperty<ICommand?> MoveUpCommandProperty =
            AvaloniaProperty.Register<PanelItem, ICommand?>(nameof(MoveUpCommand));

        public ICommand? MoveUpCommand
        {
            get => GetValue(MoveUpCommandProperty);
            set => SetValue(MoveUpCommandProperty, value);
        }

        public static readonly StyledProperty<ICommand?> MoveDownCommandProperty =
            AvaloniaProperty.Register<PanelItem, ICommand?>(nameof(MoveDownCommand));

        public ICommand? MoveDownCommand
        {
            get => GetValue(MoveDownCommandProperty);
            set => SetValue(MoveDownCommandProperty, value);
        }

        public static readonly StyledProperty<ICommand?> RemoveCommandProperty =
            AvaloniaProperty.Register<PanelItem, ICommand?>(nameof(RemoveCommand));

        public ICommand? RemoveCommand
        {
            get => GetValue(RemoveCommandProperty);
            set => SetValue(RemoveCommandProperty, value);
        }

        public static readonly StyledProperty<object?> CommandParameterProperty =
            AvaloniaProperty.Register<PanelItem, object?>(nameof(CommandParameter));

        public object? CommandParameter
        {
            get => GetValue(CommandParameterProperty);
            set => SetValue(CommandParameterProperty, value);
        }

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
            _selectedOutline = e.NameScope.Find<Border>("PART_SelectedOutline");
            UpdatePanelBackground();
            UpdateSelectedOutline();
        }

        // The outline lies outside the item by the offset, so the layout of the item does not move.
        private void UpdateSelectedOutline()
        {
            if (_selectedOutline == null)
                return;

            var offset = ReadSize(OutlineOffsetKey);
            _selectedOutline.BorderThickness = new Thickness(ReadSize(OutlineThicknessKey));
            _selectedOutline.Margin = new Thickness(-offset);
        }

        private double ReadSize(string key) => this.TryFindResource(key, out var value) && value is double size ? size : 0;

        // Only the header toggle of this item raises HeaderClicked. The buttons of the header and the items of the body do not.
        private void OnClick(RoutedEventArgs e)
        {
            if (_expander == null || e.Source is not ToggleButton toggle || !ReferenceEquals(toggle.TemplatedParent, _expander))
                return;

            RaiseEvent(new RoutedEventArgs(HeaderClickedEvent, this));
        }

        // A TemplateBinding would reset the theme background to null when no PanelBackground is set.
        private void UpdatePanelBackground()
        {
            if (_expander != null && PanelBackground != null)
                _expander.Background = PanelBackground;
        }
    }
}
