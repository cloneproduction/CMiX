// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using CMiX.UI.Popups.Placement;

namespace CMiX.UI.Popups.Input
{
    // The open popups of one window, in the order that they opened. It raises OpenedEvent and ClosedEvent on the window.
    // A popup that PopupAnchoring placed has its PopupSession.
    internal sealed class PopupSessions
    {
        public static readonly RoutedEvent<PopupEventArgs> OpenedEvent =
            RoutedEvent.Register<PopupEventArgs>("Opened", RoutingStrategies.Direct, typeof(PopupSessions));

        public static readonly RoutedEvent<PopupEventArgs> ClosedEvent =
            RoutedEvent.Register<PopupEventArgs>("Closed", RoutingStrategies.Direct, typeof(PopupSessions));

        // The open popups of a window, on the window.
        private static readonly AttachedProperty<PopupSessions?> SessionsProperty =
            AvaloniaProperty.RegisterAttached<TopLevel, PopupSessions?>("Sessions", typeof(PopupSessions));

        // The open popups of the window that holds an open popup, on the popup.
        private static readonly AttachedProperty<PopupSessions?> OpenInProperty =
            AvaloniaProperty.RegisterAttached<Popup, PopupSessions?>("OpenIn", typeof(PopupSessions));

        // The session of an open popup, on the popup.
        private static readonly AttachedProperty<PopupSession?> SessionProperty =
            AvaloniaProperty.RegisterAttached<Popup, PopupSession?>("Session", typeof(PopupSessions));

        private readonly TopLevel window;
        private readonly List<Popup> open = new();

        static PopupSessions()
        {
            Popup.IsOpenProperty.Changed.AddClassHandler<Popup>(OnIsOpenChanged);
        }

        private PopupSessions(TopLevel window)
        {
            this.window = window;
        }

        // The open popups of the window, in the order that they opened.
        public IReadOnlyList<Popup> Open => open;

        // Runs the static constructor, so the class handler exists before the first popup opens.
        internal static void Start()
        {
        }

        // The window of a popup. A popup of a context menu or a flyout is not in the tree of a window: its target, its content or its
        // logical parent tells. Avalonia opens a popup without a target at its logical parent.
        internal static TopLevel? WindowOf(Popup popup) =>
            WindowOf(TopLevel.GetTopLevel(popup) ?? (popup.PlacementTarget is { } target ? TopLevel.GetTopLevel(target) : null)
                ?? (popup.Child is { } child ? TopLevel.GetTopLevel(child) : null)
                ?? (popup.FindLogicalAncestorOfType<Control>() is { } parent ? TopLevel.GetTopLevel(parent) : null));

        // The window under a top level: the top level itself, or the window that opened a popup, through every popup of the chain.
        // Only the popups of the window that got the press count, so a popup of a window that closed does not.
        internal static TopLevel? WindowOf(TopLevel? topLevel)
        {
            while (topLevel is PopupRoot { ParentTopLevel: { } parent })
                topLevel = parent;

            return topLevel;
        }

        // The open popups of the window under the top level. They are made on the first use.
        public static PopupSessions? In(TopLevel? topLevel)
        {
            if (WindowOf(topLevel) is not { } window)
                return null;

            if (window.GetValue(SessionsProperty) is { } sessions)
                return sessions;

            sessions = new PopupSessions(window);
            window.SetValue(SessionsProperty, sessions);
            return sessions;
        }

        // The session of an open popup. It is null for a popup that PopupAnchoring did not place.
        public static PopupSession? Of(Popup popup) => popup.GetValue(SessionProperty);

        internal static void Link(Popup popup, PopupSession session) => popup.SetValue(SessionProperty, session);

        internal static void Unlink(Popup popup, PopupSession session)
        {
            if (ReferenceEquals(popup.GetValue(SessionProperty), session))
                popup.ClearValue(SessionProperty);
        }

        private static void OnIsOpenChanged(Popup popup, AvaloniaPropertyChangedEventArgs e)
        {
            var wasOpenIn = popup.GetValue(OpenInProperty);
            wasOpenIn?.open.Remove(popup);
            popup.ClearValue(OpenInProperty);
            if (popup.IsOpen)
            {
                if (In(WindowOf(popup)) is { } sessions)
                {
                    sessions.open.Add(popup);
                    popup.SetValue(OpenInProperty, sessions);
                    sessions.window.RaiseEvent(new PopupEventArgs(OpenedEvent, popup));
                }
                return;
            }

            wasOpenIn?.window.RaiseEvent(new PopupEventArgs(ClosedEvent, popup));
        }
    }
}
