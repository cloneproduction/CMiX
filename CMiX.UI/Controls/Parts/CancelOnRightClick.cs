// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace CMiX.UI.Controls.Parts
{
    // A right click on a field in an edit is an Escape, as in the other controls of CMiX, and no menu opens.
    // A field that keeps the focus after the first Escape gets a second one: the first clears the text, the second ends the edit.
    public static class CancelOnRightClick
    {
        // Call it once per field.
        public static void Install(TextBox field) =>
            field.AddHandler(InputElement.PointerPressedEvent, (_, e) => OnPointerPressed(field, e), RoutingStrategies.Tunnel);

        private static void OnPointerPressed(TextBox field, PointerPressedEventArgs e)
        {
            if (!field.IsKeyboardFocusWithin)
                return;
            if (!e.GetCurrentPoint(field).Properties.IsRightButtonPressed)
                return;

            e.Handled = true;
            RaiseEscape(field);
            if (field.IsKeyboardFocusWithin)
                RaiseEscape(field);
        }

        private static void RaiseEscape(TextBox field) =>
            field.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape, KeyModifiers = KeyModifiers.None, Source = field });
    }
}
