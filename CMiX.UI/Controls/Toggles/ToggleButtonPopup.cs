// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using CMiX.UI.VisualTree;
using CMiX.UI.Wheel;

namespace CMiX.UI.Controls.Toggles
{
    // A toggle that opens PopupContent in a dropdown under it, or at the place that PopupAnchoring.Place sets on it.
    // Its Theme and its Content give its look.
    public class ToggleButtonPopup : ToggleButton
    {
        // The template apply takes the visual children, so the popup goes back after it: its events must route through the toggle.
        private readonly Popup popup;

        static ToggleButtonPopup()
        {
            PopupWidth.MatchesButtonProperty.OverrideDefaultValue<ToggleButtonPopup>(true);
        }

        public ToggleButtonPopup()
        {
            popup = TogglePopup.DropdownOf(this);
            LogicalChildren.Add(popup);
            ToggleButtonWheel.SetIsSteppable(this, false);
        }

        protected override Type StyleKeyOverride => typeof(ToggleButton);

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            if (!VisualChildren.Contains(popup))
                VisualChildren.Add(popup);
        }

        // Input from inside the dropdown does not toggle the button, as in ComboBox.
        private bool IsInPopup(RoutedEventArgs e) => e.Source is Visual source && popup.IsInsidePopup(source);

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            if (!IsInPopup(e))
                base.OnPointerPressed(e);
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            if (!IsInPopup(e))
                base.OnPointerReleased(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (!IsInPopup(e))
                base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (!IsInPopup(e))
                base.OnKeyUp(e);
        }

        public static readonly StyledProperty<Control?> PopupContentProperty =
            LogicalPanelContent.Register<ToggleButtonPopup>(nameof(PopupContent));
        public Control? PopupContent
        {
            get => GetValue(PopupContentProperty);
            set => SetValue(PopupContentProperty, value);
        }

        // The kind icon after the plus of ToggleButtonPopupSurface. Null shows no kind icon.
        public static readonly StyledProperty<string?> IconKeyProperty =
            AvaloniaProperty.Register<ToggleButtonPopup, string?>(nameof(IconKey));
        public string? IconKey
        {
            get => GetValue(IconKeyProperty);
            set => SetValue(IconKeyProperty, value);
        }

        public static readonly StyledProperty<IBrush?> IconBrushProperty =
            AvaloniaProperty.Register<ToggleButtonPopup, IBrush?>(nameof(IconBrush));
        public IBrush? IconBrush
        {
            get => GetValue(IconBrushProperty);
            set => SetValue(IconBrushProperty, value);
        }

        public void Open() => IsChecked = true;
    }
}
