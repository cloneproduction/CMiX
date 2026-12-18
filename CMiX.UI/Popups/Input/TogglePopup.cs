// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Positioning;

namespace CMiX.UI.Popups.Input
{
    // Keeps a Popup open while its ToggleButton is checked, at the place of the toggle (UnderButton when it sets none).
    // ToggleButtonPopup is the ready-made pair.
    public static class TogglePopup
    {
        public const string DropdownClass = "dropdown";

        // The button of a popup that PopupAnchoring placed above it, so the button joins the popup at its top side.
        public const string DropdownUpClass = "dropdown-up";

        public static readonly AttachedProperty<ToggleButton?> ToggleProperty =
            AvaloniaProperty.RegisterAttached<Popup, ToggleButton?>("Toggle", typeof(TogglePopup));

        public static void SetToggle(Popup popup, ToggleButton? value) => popup.SetValue(ToggleProperty, value);
        public static ToggleButton? GetToggle(Popup popup) => popup.GetValue(ToggleProperty);

        // Builds the dropdown of a toggle: a DropdownFrame that shows the PopupContent of the toggle, at the place of the toggle.
        // The popup takes the options that the toggle sets: the width, the alignment, the close rule and the title.
        // The toggle adds the popup to its logical and visual children: only the toggle can do it.
        public static Popup DropdownOf(ToggleButton toggle)
        {
            var frame = new DropdownFrame
            {
                [!ContentControl.ContentProperty] = toggle[!ToggleButtonPopup.PopupContentProperty],
                [!PopupTitle.TextProperty] = toggle[!PopupTitle.TextProperty]
            };
            var popup = new Popup
            {
                Child = frame,
                [!PopupWidth.MatchesButtonProperty] = toggle[!PopupWidth.MatchesButtonProperty],
                [!PopupAnchoring.AlignmentProperty] = toggle[!PopupAnchoring.AlignmentProperty],
                [!PopupClose.ClosesOnPointerAwayProperty] = toggle[!PopupClose.ClosesOnPointerAwayProperty],
                [!PopupClose.PointerAwayDistanceProperty] = toggle[!PopupClose.PointerAwayDistanceProperty],
                [!PopupClose.ClosesOnClickProperty] = toggle[!PopupClose.ClosesOnClickProperty]
            };
            SetToggle(popup, toggle);
            return popup;
        }

        private static readonly AttachedProperty<Hook?> HookProperty =
            AvaloniaProperty.RegisterAttached<Popup, Hook?>("Hook", typeof(TogglePopup));

        static TogglePopup()
        {
            ToggleProperty.Changed.AddClassHandler<Popup>(OnToggleChanged);
        }

        private static void OnToggleChanged(Popup popup, AvaloniaPropertyChangedEventArgs e)
        {
            if (popup.GetValue(HookProperty) is { } oldHook)
            {
                oldHook.Detach();
                popup.ClearValue(HookProperty);
            }

            if (e.GetNewValue<ToggleButton?>() is { } toggle)
                popup.SetValue(HookProperty, new Hook(popup, toggle));
        }

        // Keeps one popup and one toggle in step. The popup keeps it in HookProperty as long as it lives.
        private sealed class Hook
        {
            private readonly Popup popup;
            private readonly ToggleButton toggle;

            public Hook(Popup popup, ToggleButton toggle)
            {
                this.popup = popup;
                this.toggle = toggle;

                // PopupClose closes the popup, so the light dismiss of Avalonia must not.
                popup.IsLightDismissEnabled = false;
                popup.PlacementTarget = toggle;
                UsePlaceOfToggle();

                // The popup opens on the press, so a drag to an entry and the release pick it (see PopupPressDrag).
                toggle.SetCurrentValue(PopupPressDrag.OpensProperty, true);

                toggle.PropertyChanged += OnTogglePropertyChanged;
                toggle.IsCheckedChanged += OnToggleChecked;
                popup.Opened += OnPopupOpened;
                popup.Closed += OnPopupClosed;
                popup.IsOpen = toggle.IsChecked == true;
            }

            public void Detach()
            {
                toggle.PropertyChanged -= OnTogglePropertyChanged;
                toggle.IsCheckedChanged -= OnToggleChecked;
                popup.Opened -= OnPopupOpened;
                popup.Closed -= OnPopupClosed;
                toggle.Classes.Remove(DropdownClass);
                popup.ClearValue(PopupAnchoring.PlaceProperty);
                if (popup.Child is DropdownFrame frame)
                    frame.ClearValue(PositionedControl.PositionProperty);
                if (ReferenceEquals(popup.PlacementTarget, toggle))
                    popup.PlacementTarget = null;
            }

            // The toggle sets the place of its popup, UnderButton when it sets none. Only UnderButton joins the toggle and the frame:
            // at another place the frame floats, so the toggle and the frame keep all their corners.
            private void UsePlaceOfToggle()
            {
                var place = PopupAnchoring.GetPlace(toggle) ?? PopupPlace.UnderButton;
                PopupAnchoring.SetPlace(popup, place);
                if (PopupPlaceStrategy.Of(place).JoinsItsButton)
                {
                    toggle.Classes.Add(DropdownClass);
                    if (popup.Child is DropdownFrame joined)
                        joined.ClearValue(PositionedControl.PositionProperty);
                }
                else
                {
                    toggle.Classes.Remove(DropdownClass);
                    if (popup.Child is DropdownFrame floating)
                        PositionedControl.SetPosition(floating, ControlPosition.All);
                }
            }

            private void OnTogglePropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
            {
                if (e.Property == PopupAnchoring.PlaceProperty)
                    UsePlaceOfToggle();
            }

            private void OnToggleChecked(object? sender, Avalonia.Interactivity.RoutedEventArgs e) =>
                popup.IsOpen = toggle.IsChecked == true;

            private void OnPopupOpened(object? sender, System.EventArgs e) => toggle.IsChecked = true;

            private void OnPopupClosed(object? sender, System.EventArgs e) => toggle.IsChecked = false;
        }
    }
}
