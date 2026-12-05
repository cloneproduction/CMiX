// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Popups.Placement;

namespace CMiX.UI.Popups.Input
{
    // Holds the close rule of a popup that PopupAnchoring places (the rule is in docs/DEVELOPMENT.md).
    public static class PopupClose
    {
        // True (the default): the popup closes when the pointer is farther than PointerAwayDistance from it and from its opener.
        public static readonly AttachedProperty<bool> ClosesOnPointerAwayProperty =
            AvaloniaProperty.RegisterAttached<AvaloniaObject, bool>("ClosesOnPointerAway", typeof(PopupClose), true);

        public static void SetClosesOnPointerAway(AvaloniaObject host, bool value) => host.SetValue(ClosesOnPointerAwayProperty, value);
        public static bool GetClosesOnPointerAway(AvaloniaObject host) => host.GetValue(ClosesOnPointerAwayProperty);

        public static readonly AttachedProperty<double> PointerAwayDistanceProperty =
            AvaloniaProperty.RegisterAttached<AvaloniaObject, double>("PointerAwayDistance", typeof(PopupClose), PointerAwayCloser.DefaultDistance);

        public static void SetPointerAwayDistance(AvaloniaObject host, double value) => host.SetValue(PointerAwayDistanceProperty, value);
        public static double GetPointerAwayDistance(AvaloniaObject host) => host.GetValue(PointerAwayDistanceProperty);

        // Raised by the content of a popup when the user picks an item, for example Enter in a search list. It closes the popup.
        public static readonly RoutedEvent<RoutedEventArgs> PickedEvent =
            RoutedEvent.Register<RoutedEventArgs>("Picked", RoutingStrategies.Bubble, typeof(PopupClose));

        public static void RaisePicked(Interactive source) => source.RaiseEvent(new RoutedEventArgs(PickedEvent, source));

        // The rule of each host.
        private static readonly ConditionalWeakTable<AvaloniaObject, Watch> watches = new();

        // The rule of each open popup, so a child finds its parent.
        private static readonly ConditionalWeakTable<Popup, Watch> openPopups = new();

        static PopupClose()
        {
            ClosesOnPointerAwayProperty.Changed.AddClassHandler<AvaloniaObject>((host, _) => Restart(host));
        }

        internal static void Attach(PopupSource source)
        {
            Detach(source.Options);
            watches.Add(source.Options, new Watch(source));
        }

        internal static void Detach(AvaloniaObject host)
        {
            if (!watches.TryGetValue(host, out var watch))
                return;

            watch.Detach();
            watches.Remove(host);
        }

        // True when the host has this rule, so an old adapter must not act on it.
        internal static bool Governs(AvaloniaObject? host) => host != null && watches.TryGetValue(host, out _);

        // A press outside ended an edit of the popup (see OutsideClick). Only the next press outside closes the popup.
        internal static void EditEndedOutside(Popup popup)
        {
            if (openPopups.TryGetValue(popup, out var watch))
                watch.StopPointerAway();
        }

        private static void Restart(AvaloniaObject host)
        {
            if (watches.TryGetValue(host, out var watch))
                watch.StartPointerAway();
        }

        // The rule of one host while it lives.
        private sealed class Watch
        {
            private readonly PopupSource source;
            private readonly AvaloniaObject host;
            private readonly EventHandler opened;
            private readonly EventHandler closed;
            private readonly PointerAwayCloser closer;
            private readonly List<Watch> children = new();
            private Watch? parent;
            private Popup? hosted;
            private Control? openedBy;
            private Control? watchedContent;
            private Window? watchedWindow;

            // A ContextMenu is not IsOpen yet when it raises Opened, so the watch keeps its own state.
            private bool watching;

            public Watch(PopupSource source)
            {
                this.source = source;
                host = source.Options;
                opened = OnOpened;
                closed = OnClosed;
                closer = new PointerAwayCloser(() => GetPointerAwayDistance(host), () => GetClosesOnPointerAway(host), () => source.Content,
                    () => openedBy, Close, NearParts);
                source.Opened += opened;
                source.Closed += closed;
            }

            // Takes the rule off the source.
            public void Detach()
            {
                source.Opened -= opened;
                source.Closed -= closed;
                Stop();
            }

            private void OnOpened(object? sender, EventArgs e)
            {
                watching = true;
                openedBy = source.Opener;
                hosted = source.Popup;
                if (hosted != null)
                    openPopups.AddOrUpdate(hosted, this);

                parent = ParentOf(openedBy);
                parent?.children.Add(this);
                WatchContent();
                StartPointerAway();
                WatchWindow();
            }

            private void OnClosed(object? sender, EventArgs e)
            {
                foreach (var child in children.ToList())
                    child.Close();

                Stop();
                FocusOpener();
                openedBy = null;
            }

            private void Stop()
            {
                watching = false;
                closer.Stop();
                UnwatchContent();
                UnwatchWindow();
                parent?.children.Remove(this);
                parent = null;
                if (hosted != null)
                    openPopups.Remove(hosted);
                hosted = null;
            }

            public void StartPointerAway()
            {
                if (!watching)
                    return;

                var source = openedBy ?? host as Visual;
                closer.Start(source == null ? null : TopLevel.GetTopLevel(source));
            }

            public void StopPointerAway() => closer.Stop();

            // The children close first, so the focus ends on the opener of this popup.
            private void Close()
            {
                foreach (var child in children.ToList())
                    child.Close();

                if (source.IsOpen)
                    source.Close();
            }

            // The root is read now: a menu closes itself on a click before the posted close runs, and then it has no parent.
            private void PostCloseChain()
            {
                var root = this;
                while (root.parent != null)
                    root = root.parent;

                Dispatcher.UIThread.Post(root.Close);
            }

            // The nearest open popup with this rule that holds the opener.
            private Watch? ParentOf(Control? control)
            {
                if (control == null)
                    return null;

                foreach (var popup in control.GetSelfAndLogicalAncestors().OfType<Popup>())
                {
                    if (openPopups.TryGetValue(popup, out var found) && found != this)
                        return found;
                }

                // An entry of the dropdown of a menu bar has the bar item as its logical parent. The popup that shows the entry is the parent.
                if (ShownBy(control) is { } shown && openPopups.TryGetValue(shown, out var host) && host != this)
                    return host;

                return null;
            }

            // The popup whose host holds the control, or null when the control is not in a popup.
            private static Popup? ShownBy(Control control)
            {
                if (control.GetVisualAncestors().OfType<IPopupHost>().FirstOrDefault() is StyledElement { Parent: Popup popup })
                    return popup;

                return null;
            }

            private IEnumerable<Control?> ChildContents() =>
                children.SelectMany(child => child.ChildContents().Prepend(child.source.Content));

            private IEnumerable<Control?> NearParts() => ChildContents().Append(source.Bar);

            private void WatchContent()
            {
                UnwatchContent();
                watchedContent = source.Content;
                if (watchedContent == null)
                    return;

                watchedContent.AddHandler(Button.ClickEvent, OnClick);
                watchedContent.AddHandler(MenuItem.ClickEvent, OnMenuItemClick, RoutingStrategies.Bubble, handledEventsToo: true);
                watchedContent.AddHandler(PickedEvent, OnPicked);
                watchedContent.AddHandler(InputElement.KeyDownEvent, OnKeyDown);
                watchedContent.PointerEntered += OnPointerEntered;
            }

            private void UnwatchContent()
            {
                if (watchedContent == null)
                    return;

                watchedContent.RemoveHandler(Button.ClickEvent, OnClick);
                watchedContent.RemoveHandler(MenuItem.ClickEvent, OnMenuItemClick);
                watchedContent.RemoveHandler(PickedEvent, OnPicked);
                watchedContent.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
                watchedContent.PointerEntered -= OnPointerEntered;
                watchedContent = null;
            }

            // A press, a drag and a release on an entry also raise the click (see PopupPressDrag).
            private void OnClick(object? sender, RoutedEventArgs e)
            {
                if (e.Source is Button and not ToggleButton and not RepeatButton)
                    PostCloseChain();
            }

            private void OnMenuItemClick(object? sender, RoutedEventArgs e)
            {
                if (e.Source is MenuItem { HasSubMenu: false, StaysOpenOnClick: false })
                    PostCloseChain();
            }

            private void OnPicked(object? sender, RoutedEventArgs e) => PostCloseChain();

            private void OnKeyDown(object? sender, KeyEventArgs e)
            {
                if (e.Handled || e.Key != Key.Escape)
                    return;

                e.Handled = true;
                Close();
            }

            // The pointer is back in the content, so the pointer going away closes the popup again.
            private void OnPointerEntered(object? sender, PointerEventArgs e) => StartPointerAway();

            // A popup is a window of its own on top of every other. A click in another application must not leave it above that application.
            private void WatchWindow()
            {
                UnwatchWindow();
                var source = openedBy ?? host as Visual;
                var topLevel = source == null ? null : TopLevel.GetTopLevel(source);
                while (topLevel is PopupRoot { ParentTopLevel: { } below })
                    topLevel = below;

                watchedWindow = topLevel as Window;
                if (watchedWindow != null)
                    watchedWindow.Deactivated += OnWindowDeactivated;
            }

            private void UnwatchWindow()
            {
                if (watchedWindow != null)
                    watchedWindow.Deactivated -= OnWindowDeactivated;

                watchedWindow = null;
            }

            private void OnWindowDeactivated(object? sender, EventArgs e) => Close();

            private void FocusOpener()
            {
                if (openedBy is { IsEffectivelyVisible: true } control && TopLevel.GetTopLevel(control) != null && control.Focus())
                    return;

                var mainWindow = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
                mainWindow?.Focus();
            }
        }
    }
}
