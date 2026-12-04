// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CMiX.UI.VisualTree;

namespace CMiX.UI.Popups
{
    // A press outside the open popups (a panel, a dropdown, a menu, a flyout) only ends them, and does nothing else: the control
    // under the pointer gets neither the press nor its release, so a click does not select a row and a right click opens no menu.
    // When a popup that the press is outside of has a control in a mode, the press ends the mode and the popup stays open. Else
    // the press closes every popup that it is outside of. A popup that holds the point stays open, and so do the popups that were
    // open before it: a press in a menu closes the panel that opened beside the menu, not the menu. A press on the row that opened a
    // submenu or a flyout counts as a press in that popup. That popup has no light dismiss. A tooltip is not a popup here.
    // Install it once for the application. It listens on every top level, the windows and the popups.
    public static class OutsideClick
    {
        // The input of a window and of its popups, on the window.
        private static readonly AttachedProperty<Input?> InputProperty =
            AvaloniaProperty.RegisterAttached<TopLevel, Input?>("Input", typeof(OutsideClick));

        // The input that holds an open popup, on the popup.
        private static readonly AttachedProperty<Input?> OpenInProperty =
            AvaloniaProperty.RegisterAttached<Popup, Input?>("OpenIn", typeof(OutsideClick));

        // True on an open popup whose light dismiss OutsideClick turned off. A flyout uses its popup again, so the popup gets it back at the close.
        private static readonly AttachedProperty<bool> LightDismissOffProperty =
            AvaloniaProperty.RegisterAttached<Popup, bool>("LightDismissOff", typeof(OutsideClick));

        // True when the class handlers are added. They are added once for the application.
        private static bool installed;

        public static void Install()
        {
            if (installed)
                return;

            installed = true;
            Popup.IsOpenProperty.Changed.AddClassHandler<Popup>((popup, _) =>
            {
                var wasOpenIn = popup.GetValue(OpenInProperty);
                wasOpenIn?.Open.Remove(popup);
                popup.ClearValue(OpenInProperty);
                if (popup.IsOpen)
                {
                    if (InputOf(WindowOf(popup)) is { } input)
                    {
                        input.Open.Add(popup);
                        popup.SetValue(OpenInProperty, input);
                    }
                    TurnOffLightDismiss(popup);
                    return;
                }

                GiveBackLightDismiss(popup);
                if (wasOpenIn != null && Counts(popup, ignoreOpen: true))
                    wasOpenIn.MarkClosedNow();
            });
            InputElement.PointerPressedEvent.AddClassHandler<TopLevel>(OnPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
            InputElement.PointerReleasedEvent.AddClassHandler<TopLevel>(OnReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
        }

        // Takes the press and its release, so no control sees them. A control uses it when a press only ends what the control does.
        public static void Take(PointerPressedEventArgs e)
        {
            e.Handled = true;
            if (InputOf(TopLevel.GetTopLevel(e.Source as Visual)) is { } input)
                input.Taken = e.Pointer;
        }

        // True when a press of the pointer in the window of the visual was taken and its release has not come yet.
        internal static bool Took(Visual visual, IPointer pointer) =>
            InputOf(TopLevel.GetTopLevel(visual)) is { Taken: { } taken } && ReferenceEquals(taken, pointer);

        // The input of the window under the top level. It is made on the first use.
        private static Input? InputOf(TopLevel? topLevel)
        {
            if (WindowOf(topLevel) is not { } window)
                return null;

            if (window.GetValue(InputProperty) is { } input)
                return input;

            input = new Input();
            window.SetValue(InputProperty, input);
            return input;
        }

        private static void OnPressed(TopLevel root, PointerPressedEventArgs e)
        {
            if (e.Handled || InputOf(root) is not { } input)
                return;

            var point = ScreenOf.Pointer(e, root);
            var window = WindowOf(root);

            // A menu closes itself on the press, before the press reaches the windows. The press closed it, so it does nothing else.
            if (input.ClosedNow)
            {
                Take(input, e);
                return;
            }

            var popups = input.Open.Where(popup => Counts(popup) && ReferenceEquals(WindowOf(popup), window)).ToList();
            var inside = popups.FindLastIndex(popup => Holds(popup, point) || OpensFromRowAt(popup, point));
            var outside = popups.Skip(inside + 1).ToList();
            if (outside.Count == 0)
                return;

            // A left press commits the modes and a right press cancels them. The popup stays open until the next press outside: the
            // pointer going away does not close it any more.
            Func<Control?, bool> endModes = PointerAwayCloser.CommitModes;
            if (e.GetCurrentPoint(root).Properties.IsRightButtonPressed)
                endModes = PointerAwayCloser.CancelModes;
            var editing = outside.Where(popup => endModes(popup.Child)).ToList();
            foreach (var popup in editing)
                PopupClose.EditEndedOutside(popup);

            if (editing.Count == 0)
            {
                for (var i = outside.Count - 1; i >= 0; i--)
                    Close(outside[i]);
            }

            Take(input, e);
        }

        private static void Take(Input input, PointerPressedEventArgs e)
        {
            e.Handled = true;
            input.Taken = e.Pointer;
        }

        // The popup of a menu item, a drop-down or a context menu takes IsOpen from its owner with a binding of its template. A value set
        // with IsOpen = false is stronger than that binding and stays: the owner opens again, but the popup does not. SetCurrentValue
        // keeps the binding, so the owner closes with the popup and can open it again. A popup of the menu bar of the window closes the
        // whole menu, so the bar leaves its open mode.
        private static void Close(Popup popup)
        {
            if (PopupClose.BarOf(popup) is { } bar)
            {
                bar.Close();
                if (!popup.IsOpen)
                    return;
            }

            popup.SetCurrentValue(Popup.IsOpenProperty, false);
        }

        private static void OnReleased(TopLevel root, PointerReleasedEventArgs e)
        {
            if (InputOf(root) is not { Taken: { } taken } input || !ReferenceEquals(taken, e.Pointer))
                return;

            input.Taken = null;
            e.Handled = true;
        }

        // The window of a popup. A popup of a context menu or a flyout is not in the tree of a window: its target or its content tells.
        internal static TopLevel? WindowOf(Popup popup) =>
            WindowOf(TopLevel.GetTopLevel(popup) ?? (popup.PlacementTarget is { } target ? TopLevel.GetTopLevel(target) : null)
                ?? (popup.Child is { } child ? TopLevel.GetTopLevel(child) : null));

        // The window under a top level: the top level itself, or the window that opened a popup, through every popup of the chain.
        // Only the popups of the window that got the press count, so a popup of a window that closed does not.
        internal static TopLevel? WindowOf(TopLevel? topLevel)
        {
            while (topLevel is PopupRoot { ParentTopLevel: { } parent })
                topLevel = parent;

            return topLevel;
        }

        // A tooltip and a popup that takes no pointer do not count.
        private static bool Counts(Popup popup) => Counts(popup, ignoreOpen: false);

        private static bool Counts(Popup popup, bool ignoreOpen) =>
            (ignoreOpen || popup.IsOpen) && popup.Child is Control child && child is not ToolTip && child.IsHitTestVisible && child.IsEffectivelyVisible;

        private static bool Holds(Popup popup, PixelPoint point)
        {
            if (popup.Child is not Control child || TopLevel.GetTopLevel(child) == null)
                return false;

            return ScreenOf.Rect(child).Contains(point);
        }

        // The row of a submenu or the row that a flyout opens beside. A top row of the menu bar is not a row of a menu: a press on it
        // still closes its menu, and its popup keeps its light dismiss.
        private static MenuItem? RowOf(Popup popup)
        {
            var row = popup.TemplatedParent as MenuItem ?? popup.PlacementTarget as MenuItem;
            if (row is { Parent: Menu })
                return null;

            return row;
        }

        private static void TurnOffLightDismiss(Popup popup)
        {
            if (RowOf(popup) == null || !popup.IsLightDismissEnabled)
                return;

            popup.IsLightDismissEnabled = false;
            popup.SetValue(LightDismissOffProperty, true);
        }

        private static void GiveBackLightDismiss(Popup popup)
        {
            if (!popup.GetValue(LightDismissOffProperty))
                return;

            popup.ClearValue(LightDismissOffProperty);
            popup.IsLightDismissEnabled = true;
        }

        private static bool OpensFromRowAt(Popup popup, PixelPoint point) =>
            RowOf(popup) is { } row && ScreenOf.Rect(row).Contains(point);

        // The press input of one window and of its popups.
        private sealed class Input
        {
            // The open popups of the window, in the order that they opened.
            public List<Popup> Open { get; } = new();

            // The pointer of a press that was taken. Its release is taken too.
            public IPointer? Taken { get; set; }

            // True when a popup of the window closed in the input that runs now. It is cleared after that input.
            public bool ClosedNow { get; private set; }

            public void MarkClosedNow()
            {
                if (ClosedNow)
                    return;

                ClosedNow = true;
                Dispatcher.UIThread.Post(() => ClosedNow = false, DispatcherPriority.Background);
            }
        }
    }
}
