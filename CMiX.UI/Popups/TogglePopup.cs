// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace CMiX.UI.Popups
{
    // The standard way to open a Popup with a ToggleButton. Set it on the Popup:
    //     <Popup ui:TogglePopup.Toggle="{Binding ElementName=MyToggle}">
    // The popup is open while the toggle is checked. The popup has the toggle as its placement target, no light dismiss,
    // and the place UnderButton: PopupAnchoring places it and PopupClose closes it.
    // The way the popup closes is set with ClosesOnPointerAway and PointerAwayDistance (see below).
    // The width follows PopupWidth. With MatchesToggleWidth the card is as wide as the toggle:
    //     <Popup ui:TogglePopup.Toggle="{Binding ElementName=MyToggle}" ui:TogglePopup.MatchesToggleWidth="True">
    // The toggle has the class DropdownClass while the hook is on, so ToggleButton.Dropdown.axaml joins it to its dropdown.
    public static class TogglePopup
    {
        public const string DropdownClass = "dropdown";

        // The button of a popup that PopupAnchoring placed above it, so the button joins the popup at its top side.
        public const string DropdownUpClass = "dropdown-up";

        public static readonly AttachedProperty<ToggleButton?> ToggleProperty =
            AvaloniaProperty.RegisterAttached<Popup, ToggleButton?>("Toggle", typeof(TogglePopup));

        public static void SetToggle(Popup popup, ToggleButton? value) => popup.SetValue(ToggleProperty, value);
        public static ToggleButton? GetToggle(Popup popup) => popup.GetValue(ToggleProperty);

        // True: the card is as wide as its toggle when the popup opens (PopupWidth.MatchesButton).
        public static readonly AttachedProperty<bool> MatchesToggleWidthProperty =
            AvaloniaProperty.RegisterAttached<Popup, bool>("MatchesToggleWidth", typeof(TogglePopup));

        public static void SetMatchesToggleWidth(Popup popup, bool value) => popup.SetValue(MatchesToggleWidthProperty, value);
        public static bool GetMatchesToggleWidth(Popup popup) => popup.GetValue(MatchesToggleWidthProperty);

        // True (the default): the popup closes when the pointer is farther than PointerAwayDistance from the popup and from the toggle.
        // False: only a press outside the popup, a click on a button of it, or the toggle closes it.
        // The two properties set PopupClose.ClosesOnPointerAway and PopupClose.PointerAwayDistance on the popup.
        public static readonly AttachedProperty<bool> ClosesOnPointerAwayProperty =
            AvaloniaProperty.RegisterAttached<Popup, bool>("ClosesOnPointerAway", typeof(TogglePopup), true);

        public static void SetClosesOnPointerAway(Popup popup, bool value) => popup.SetValue(ClosesOnPointerAwayProperty, value);
        public static bool GetClosesOnPointerAway(Popup popup) => popup.GetValue(ClosesOnPointerAwayProperty);

        public static readonly AttachedProperty<double> PointerAwayDistanceProperty =
            AvaloniaProperty.RegisterAttached<Popup, double>("PointerAwayDistance", typeof(TogglePopup), PointerAwayCloser.DefaultDistance);

        public static void SetPointerAwayDistance(Popup popup, double value) => popup.SetValue(PointerAwayDistanceProperty, value);
        public static double GetPointerAwayDistance(Popup popup) => popup.GetValue(PointerAwayDistanceProperty);

        private static readonly ConditionalWeakTable<Popup, Hook> hooks = new();

        static TogglePopup()
        {
            ToggleProperty.Changed.AddClassHandler<Popup>(OnToggleChanged);
            MatchesToggleWidthProperty.Changed.AddClassHandler<Popup>((popup, e) => PopupWidth.SetMatchesButton(popup, e.GetNewValue<bool>()));
            ClosesOnPointerAwayProperty.Changed.AddClassHandler<Popup>((popup, e) => PopupClose.SetClosesOnPointerAway(popup, e.GetNewValue<bool>()));
            PointerAwayDistanceProperty.Changed.AddClassHandler<Popup>((popup, e) => PopupClose.SetPointerAwayDistance(popup, e.GetNewValue<double>()));
        }

        private static void OnToggleChanged(Popup popup, AvaloniaPropertyChangedEventArgs e)
        {
            if (hooks.TryGetValue(popup, out var oldHook))
            {
                oldHook.Detach();
                hooks.Remove(popup);
            }

            if (e.GetNewValue<ToggleButton?>() is { } toggle)
                hooks.Add(popup, new Hook(popup, toggle));
        }

        // Keeps one popup and one toggle in step. The table of hooks keeps it as long as the popup lives.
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
                PopupAnchoring.SetPlace(popup, PopupPlace.UnderButton);

                // The popup opens on the press, so a drag to a row and the release pick it (see PopupPressDrag).
                toggle.SetCurrentValue(Button.ClickModeProperty, ClickMode.Press);
                toggle.Classes.Add(DropdownClass);

                toggle.IsCheckedChanged += OnToggleChecked;
                popup.Opened += OnPopupOpened;
                popup.Closed += OnPopupClosed;
                popup.IsOpen = toggle.IsChecked == true;
            }

            public void Detach()
            {
                toggle.IsCheckedChanged -= OnToggleChecked;
                popup.Opened -= OnPopupOpened;
                popup.Closed -= OnPopupClosed;
                toggle.Classes.Remove(DropdownClass);
                popup.ClearValue(PopupAnchoring.PlaceProperty);
                if (ReferenceEquals(popup.PlacementTarget, toggle))
                    popup.PlacementTarget = null;
            }

            private void OnToggleChecked(object? sender, Avalonia.Interactivity.RoutedEventArgs e) =>
                popup.IsOpen = toggle.IsChecked == true;

            private void OnPopupOpened(object? sender, System.EventArgs e) => toggle.IsChecked = true;

            private void OnPopupClosed(object? sender, System.EventArgs e) => toggle.IsChecked = false;
        }
    }
}
