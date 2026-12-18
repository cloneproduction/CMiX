// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CMiX.UI.Modes;
using CMiX.UI.Popups.Input;
using CMiX.UI.Values;

namespace CMiX.UI.KeyHints
{
    // The key hints of one window: the hints of the control under the pointer. While a temporary mode runs, a pointer outside its owner
    // gives the hints of the owner. A mode that takes every left press gives the hints of its owner everywhere.
    // It sets Content on the window. A popup gives its hints to the window that opened it.
    public sealed class KeyHintPointer
    {
        // What the footer of the window shows, on the window. Null when the shown control has no hints.
        public static readonly AttachedProperty<KeyHintContent?> ContentProperty =
            AvaloniaProperty.RegisterAttached<TopLevel, KeyHintContent?>("Content", typeof(KeyHintPointer));

        public static KeyHintContent? GetContent(TopLevel window) => window.GetValue(ContentProperty);

        // The modifiers that the user holds, on the window. The footer draws the hints of these modifiers brighter.
        public static readonly AttachedProperty<KeyModifiers> HeldModifiersProperty =
            AvaloniaProperty.RegisterAttached<TopLevel, KeyModifiers>("HeldModifiers", typeof(KeyHintPointer));

        public static KeyModifiers GetHeldModifiers(TopLevel window) => window.GetValue(HeldModifiersProperty);

        // The key hints of a window, on the window.
        private static readonly AttachedProperty<KeyHintPointer?> PointerProperty =
            AvaloniaProperty.RegisterAttached<TopLevel, KeyHintPointer?>("Pointer", typeof(KeyHintPointer));

        private readonly TopLevel window;
        private readonly List<Control> held = new();
        private readonly HashSet<Control> heldTakingClick = new();
        private Visual? pointed;

        static KeyHintPointer()
        {
            InputElement.PointerMovedEvent.AddClassHandler<TopLevel>(OnMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
            InputElement.PointerExitedEvent.AddClassHandler<TopLevel>(OnExited, handledEventsToo: true);
            InputElement.KeyDownEvent.AddClassHandler<TopLevel>(OnKeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
            InputElement.KeyUpEvent.AddClassHandler<TopLevel>(OnKeyUp, RoutingStrategies.Tunnel, handledEventsToo: true);
            KeyHintSource.HintsProperty.Changed.AddClassHandler<Control>(OnHintsChanged);
        }

        private KeyHintPointer(TopLevel window)
        {
            this.window = window;
        }

        // Runs the static constructor, so the class handlers exist before the first move.
        public static void Start()
        {
        }

        // The key hints of the window under a top level. A popup root gives the window that opened the popup. They are made on the first use.
        public static KeyHintPointer? Of(TopLevel? topLevel)
        {
            if (PopupSessions.WindowOf(topLevel) is not { } found)
                return null;

            if (found.GetValue(PointerProperty) is { } pointer)
                return pointer;

            pointer = new KeyHintPointer(found);
            found.SetValue(PointerProperty, pointer);
            return pointer;
        }

        // The owner of a running temporary mode. The last held owner whose walk finds hints wins over a pointer outside it.
        public void Hold(Control owner)
        {
            held.Add(owner);
            Show();
        }

        // The owner of a mode that takes every left press. No control under the pointer acts on a click, so the owner wins everywhere.
        public void HoldTakingClick(Control owner)
        {
            heldTakingClick.Add(owner);
            Hold(owner);
        }

        public void Release(Control owner)
        {
            held.Remove(owner);
            heldTakingClick.Remove(owner);
            Show();
        }

        // The control that the pointer is on. The move handler calls it, and a test calls it for a popup that the window does not see.
        internal void Point(Visual? control)
        {
            pointed = control;
            Show();
        }

        private static void OnMoved(TopLevel topLevel, PointerEventArgs e)
        {
            if (Of(topLevel) is not { } pointer)
                return;

            pointer.window.SetValue(HeldModifiersProperty, e.KeyModifiers);
            pointer.Point((e.Pointer.Captured ?? e.Source) as Visual);
        }

        // The modifiers of a key event can miss the modifier key of the event itself. The key adds its modifier when it goes down.
        private static void OnKeyDown(TopLevel topLevel, KeyEventArgs e)
        {
            Of(topLevel)?.window.SetValue(HeldModifiersProperty, e.KeyModifiers | ModifierOf(e.Key));
        }

        // The key removes its modifier when it goes up.
        private static void OnKeyUp(TopLevel topLevel, KeyEventArgs e)
        {
            Of(topLevel)?.window.SetValue(HeldModifiersProperty, e.KeyModifiers & ~ModifierOf(e.Key));
        }

        private static KeyModifiers ModifierOf(Key key)
        {
            switch (key)
            {
                case Key.LeftShift:
                case Key.RightShift:
                    return KeyModifiers.Shift;
                case Key.LeftCtrl:
                case Key.RightCtrl:
                    return KeyModifiers.Control;
                case Key.LeftAlt:
                case Key.RightAlt:
                    return KeyModifiers.Alt;
                default:
                    return KeyModifiers.None;
            }
        }

        // A move from a popup back to the window raises the exit on the popup. Only the exit of the top level of the pointed control clears it.
        // The exit handler calls it, and a test calls it for a popup root that the headless platform cannot make.
        internal void Leave(TopLevel topLevel)
        {
            if (pointed is { } control && TopLevel.GetTopLevel(control) == topLevel)
                Point(null);
        }

        private static void OnExited(TopLevel topLevel, PointerEventArgs e)
        {
            Of(topLevel)?.Leave(topLevel);
        }

        private static void OnHintsChanged(Control control, AvaloniaPropertyChangedEventArgs e)
        {
            if (PopupSessions.WindowOf(TopLevel.GetTopLevel(control))?.GetValue(PointerProperty) is { } pointer)
                pointer.Show();
        }

        // The control that the footer shows. The last held control is the scope. With no scope, or with the pointer inside the scope, the
        // pointed control answers. Outside the scope, the scope answers.
        private Visual? Shown()
        {
            var scope = LastHeld();
            if (scope == null)
                return pointed;

            if (heldTakingClick.Contains(scope))
                return scope;

            if (PressEndsMode.Holds(scope, pointed))
                return pointed;

            return scope;
        }

        // The last held control. A held control whose walk finds no hints is no scope.
        private Control? LastHeld()
        {
            if (held.Count == 0)
                return null;

            var last = held[^1];
            if (KeyHintSource.Nearest(last) == null)
                return null;

            return last;
        }

        private void Show() => window.SetValue(ContentProperty, ContentOf(Shown()));

        // The hints of the nearest source, and the first title on the way from the control up to the source, both included.
        private static KeyHintContent? ContentOf(Visual? from)
        {
            if (KeyHintSource.Nearest(from) is not { } source)
                return null;

            return new KeyHintContent(TitleOf(from, source), KeyHintSource.GetHints(source)!);
        }

        private static string TitleOf(Visual? from, Control source)
        {
            foreach (var at in KeyHintSource.Walk(from))
            {
                if (at is Control control && ControlTitle.Of(control) is { Length: > 0 } title)
                    return title;

                if (at == source)
                    break;
            }

            return string.Empty;
        }
    }
}
