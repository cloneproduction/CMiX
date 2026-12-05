// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.LogicalTree;

namespace CMiX.UI.Popups.Placement
{
    // The host of a popup that is an Avalonia Popup.
    internal sealed class PopupSourcePopup : PopupSource
    {
        private readonly Popup popup;

        public PopupSourcePopup(Popup popup)
        {
            this.popup = popup;
        }

        public override AvaloniaObject Options => popup;

        public override Popup? Popup => popup;

        public override Control? Content => popup.Child;

        public override Control? Opener => popup.PlacementTarget ?? popup.Parent as Control;

        public override bool IsOpen => popup.IsOpen;

        public override Menu? Bar => BarOf(popup);

        public override event EventHandler? Opened
        {
            add => popup.Opened += value;
            remove => popup.Opened -= value;
        }

        public override event EventHandler? Closed
        {
            add => popup.Closed += Generic(value);
            remove => popup.Closed -= Generic(value);
        }

        // The binding of the template of a ComboBox keeps working when the value is set as the current value.
        // A popup of the menu bar closes the whole bar, so the bar leaves its open mode.
        public override void Close()
        {
            if (BarOf(popup) is { } bar)
            {
                bar.Close();
                if (!popup.IsOpen)
                    return;
            }

            if (popup.PlacementTarget is ToggleButton toggle)
                toggle.SetCurrentValue(ToggleButton.IsCheckedProperty, false);

            popup.SetCurrentValue(Popup.IsOpenProperty, false);
        }

        public override void UseCustomPlacement(CustomPopupPlacementCallback callback)
        {
            popup.Placement = PlacementMode.Custom;
            popup.CustomPopupPlacementCallback = callback;
        }

        public override void ClearCustomPlacement()
        {
            popup.ClearValue(Popup.PlacementProperty);
            popup.ClearValue(Popup.CustomPopupPlacementCallbackProperty);
        }

        // Two calls with one handler give two equal delegates, so a remove finds the delegate of the add.
        private static EventHandler<EventArgs>? Generic(EventHandler? handler)
        {
            if (handler == null)
                return null;

            return handler.Invoke;
        }

        // The menu bar of the window that holds the item of a popup, or null.
        private static Menu? BarOf(Popup popup)
        {
            if (popup.TemplatedParent is MenuItem item)
                return item.FindLogicalAncestorOfType<Menu>();

            return null;
        }
    }
}
