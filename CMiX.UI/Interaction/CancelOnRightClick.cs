// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace CMiX.UI.Interaction
{
    // A TextBox with the focus is in a mode: a right press anywhere is an Escape and opens no menu, a left press outside moves the focus away.
    // A field that keeps the focus after the first Escape gets a second one: the first clears the text, the second ends the edit.
    // A field that keeps the focus after the second Escape ignores Escape, so the rule moves the focus away.
    public static class CancelOnRightClick
    {
        // Call it once, when the application starts.
        public static void InstallForEveryTextBox()
        {
            InputElement.GotFocusEvent.AddClassHandler<TextBox>(OnGotFocus);
            InputElement.LostFocusEvent.AddClassHandler<TextBox>(OnLostFocus);
        }

        private static void OnGotFocus(TextBox field, GotFocusEventArgs e)
        {
            if (!ReferenceEquals(e.Source, field))
                return;

            // A control with its own mode holds this field and ends the mode itself.
            if (HasModeAncestor(field))
                return;

            // TextEdit ends the typing of this field itself.
            if (TextEdit.IsSetOn(field))
                return;

            End(field);
            field.SetValue(TypingMode.PressProperty, PressEndsMode.Start(field, new TypingMode(field)));
        }

        private static bool HasModeAncestor(Visual field)
        {
            for (var parent = field.GetVisualParent(); parent != null; parent = parent.GetVisualParent())
            {
                if (parent is IModeTemporary)
                    return true;
            }
            return false;
        }

        private static void OnLostFocus(TextBox field, RoutedEventArgs e)
        {
            if (ReferenceEquals(e.Source, field))
                End(field);
        }

        private static void End(TextBox field)
        {
            field.GetValue(TypingMode.PressProperty)?.Dispose();
            field.ClearValue(TypingMode.PressProperty);
        }

        private sealed class TypingMode : IModeTemporary
        {
            // The rule of the press while the field has the focus.
            public static readonly AttachedProperty<PressEndsMode?> PressProperty =
                AvaloniaProperty.RegisterAttached<TypingMode, TextBox, PressEndsMode?>("Press");

            private readonly TextBox _field;

            public TypingMode(TextBox field)
            {
                _field = field;
            }

            public bool IsInMode => _field.IsKeyboardFocusWithin;

            public void CommitMode() => TopLevel.GetTopLevel(_field)?.FocusManager?.ClearFocus();

            public void CancelMode()
            {
                RaiseEscape();
                if (_field.IsKeyboardFocusWithin)
                    RaiseEscape();
                if (_field.IsKeyboardFocusWithin)
                    CommitMode();
            }

            private void RaiseEscape() =>
                _field.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape, KeyModifiers = KeyModifiers.None, Source = _field });
        }
    }
}
