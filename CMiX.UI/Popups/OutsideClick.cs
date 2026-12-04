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
using CMiX.UI.Interaction;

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
        // The open popups, in the order that they opened.
        private static readonly List<Popup> open = new();
        private static bool installed;

        // The open popups whose light dismiss OutsideClick turned off. A flyout uses its popup again, so the popup gets it back at the close.
        private static readonly List<Popup> lightDismissOff = new();

        // The pointer of a press that was taken. Its release is taken too.
        private static IPointer? taken;

        public static void Install()
        {
            if (installed)
                return;

            installed = true;
            Popup.IsOpenProperty.Changed.AddClassHandler<Popup>((popup, _) =>
            {
                var wasOpen = open.Remove(popup);
                if (popup.IsOpen)
                {
                    open.Add(popup);
                    TurnOffLightDismiss(popup);
                    return;
                }

                GiveBackLightDismiss(popup);
                if (wasOpen && Counts(popup, ignoreOpen: true))
                    ClosedNow(popup);
            });
            InputElement.PointerPressedEvent.AddClassHandler<TopLevel>(OnPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
            InputElement.PointerReleasedEvent.AddClassHandler<TopLevel>(OnReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
        }

        // Takes the press and its release, so no control sees them. A control uses it when a press only ends what the control does.
        public static void Take(PointerPressedEventArgs e)
        {
            e.Handled = true;
            taken = e.Pointer;
        }

        // True when a press of the pointer was taken and its release has not come yet.
        internal static bool Took(IPointer pointer) => taken != null && ReferenceEquals(taken, pointer);

        private static void OnPressed(TopLevel root, PointerPressedEventArgs e)
        {
            if (e.Handled)
                return;

            var point = ScreenOf.Pointer(e, root);
            var window = WindowOf(root);

            // A menu closes itself on the press, before the press reaches the windows. The press closed it, so it does nothing else.
            if (closedNow.Contains(window))
            {
                Take(e);
                return;
            }

            var popups = open.Where(popup => Counts(popup) && ReferenceEquals(WindowOf(popup), window)).ToList();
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

            Take(e);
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
            if (taken == null || !ReferenceEquals(taken, e.Pointer))
                return;

            taken = null;
            e.Handled = true;
        }

        // The window of a popup. A popup of a context menu or a flyout is not in the tree of a window: its target or its content tells.
        private static TopLevel? WindowOf(Popup popup) =>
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

        // The windows whose popups closed in the input that runs now. The list is cleared after that input.
        private static readonly List<TopLevel> closedNow = new();

        private static void ClosedNow(Popup popup)
        {
            if (WindowOf(popup) is not { } window)
                return;

            if (closedNow.Count == 0)
                Dispatcher.UIThread.Post(closedNow.Clear, DispatcherPriority.Background);
            closedNow.Add(window);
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
            lightDismissOff.Add(popup);
        }

        private static void GiveBackLightDismiss(Popup popup)
        {
            if (lightDismissOff.Remove(popup))
                popup.IsLightDismissEnabled = true;
        }

        private static bool OpensFromRowAt(Popup popup, PixelPoint point) =>
            RowOf(popup) is { } row && ScreenOf.Rect(row).Contains(point);
    }
}
