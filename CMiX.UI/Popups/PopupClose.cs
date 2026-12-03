// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Diagnostics;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace CMiX.UI.Popups
{
    // The close rule of a popup at a place. PopupAnchoring.Use attaches it to the Popup, the flyout or the ContextMenu.
    //     The pointer goes away: the popup closes (see PointerAwayCloser). Set ClosesOnPointerAway and PointerAwayDistance on the host.
    //     A popup that opens from a control inside another popup is the child of that popup. The pointer near a child is near its parent.
    //     The pointer near the menu bar is near the dropdown of a menu bar item. The dropdown closes the whole bar (Menu.Close).
    //     Escape closes the top popup only. A pick closes the popup and every popup that it is a child of.
    //     A pick is a click of a Button or of a menu row, or the routed event Picked of the content.
    //     The window of the popup is deactivated: the popup closes.
    //     The popup closes: the focus goes back to the control that opened it, or to the main window when that control is gone.
    // The old adapters (ClosePopupBehavior, CloseFlyoutOnPointerAwayBehavior, ContextMenuPointerAway) do nothing on a host that has this rule.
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

        internal static void Attach(Popup popup)
        {
            Detach(popup);
            var watch = new Watch(popup, () => popup.Child, () => popup.PlacementTarget ?? popup.Parent as Control, () => popup,
                () => popup.IsOpen, () => ClosePopup(popup), () => BarOf(popup));
            watches.Add(popup, watch);
            popup.Opened += watch.OnOpened;
            popup.Closed += watch.OnClosed;
        }

        internal static void Attach(PopupFlyoutBase flyout)
        {
            Detach(flyout);
            var watch = new Watch(flyout, () => ContentOf(flyout), () => flyout.Target, () => ContentOf(flyout)?.Parent as Popup,
                () => flyout.IsOpen, flyout.Hide, () => null);
            watches.Add(flyout, watch);
            flyout.Opened += watch.OnOpened;
            flyout.Closed += watch.OnClosed;
        }

        internal static void Attach(ContextMenu menu)
        {
            Detach(menu);
            // The companion of ContextMenuPointerAway is near the menu. This bridge goes in step 5.2.
            var watch = new Watch(menu, () => menu, () => menu.PlacementTarget ?? (menu.Parent as Popup)?.PlacementTarget, () => menu.Parent as Popup,
                () => menu.IsOpen, menu.Close, () => ContextMenuPointerAway.GetCompanion(menu));
            watches.Add(menu, watch);
            menu.Opened += watch.OnOpened;
            menu.Closed += watch.OnClosed;
        }

        internal static void Detach(AvaloniaObject host)
        {
            if (!watches.TryGetValue(host, out var watch))
                return;

            switch (host)
            {
                case Popup popup:
                    popup.Opened -= watch.OnOpened;
                    popup.Closed -= watch.OnClosed;
                    break;

                case PopupFlyoutBase flyout:
                    flyout.Opened -= watch.OnOpened;
                    flyout.Closed -= watch.OnClosed;
                    break;

                case ContextMenu menu:
                    menu.Opened -= watch.OnOpened;
                    menu.Closed -= watch.OnClosed;
                    break;
            }

            watch.Stop();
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

        // The presenter that holds the content of an open flyout.
        private static Control? ContentOf(PopupFlyoutBase flyout) => (flyout as IPopupHostProvider)?.PopupHost?.Presenter?.Child;

        // The menu bar of the window that holds the item of a popup, or null.
        internal static Menu? BarOf(Popup popup)
        {
            if (popup.TemplatedParent is MenuItem item)
                return item.FindLogicalAncestorOfType<Menu>();

            return null;
        }

        // The binding of the template of a ComboBox keeps working when the value is set as the current value.
        // A popup of the menu bar closes the whole bar, so the bar leaves its open mode.
        private static void ClosePopup(Popup popup)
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

        // The rule of one host while it lives.
        private sealed class Watch
        {
            private readonly AvaloniaObject host;
            private readonly Func<Control?> content;
            private readonly Func<Control?> opener;
            private readonly Func<Popup?> hostedPopup;
            private readonly Func<bool> isOpen;
            private readonly Action hide;
            private readonly Func<Control?> near;
            private readonly PointerAwayCloser closer;
            private readonly List<Watch> children = new();
            private Watch? parent;
            private Popup? hosted;
            private Control? openedBy;
            private Control? watchedContent;
            private Window? watchedWindow;

            // A ContextMenu is not IsOpen yet when it raises Opened, so the watch keeps its own state.
            private bool watching;

            // The pointer near the control that near gives is near the popup, as the menu bar for its dropdown.
            public Watch(AvaloniaObject host, Func<Control?> content, Func<Control?> opener, Func<Popup?> hostedPopup, Func<bool> isOpen, Action hide,
                         Func<Control?> near)
            {
                this.host = host;
                this.content = content;
                this.opener = opener;
                this.hostedPopup = hostedPopup;
                this.isOpen = isOpen;
                this.hide = hide;
                this.near = near;
                closer = new PointerAwayCloser(() => GetPointerAwayDistance(host), () => GetClosesOnPointerAway(host), content, () => openedBy,
                    Close, NearParts);
            }

            public void OnOpened(object? sender, EventArgs e)
            {
                watching = true;
                openedBy = opener();
                hosted = hostedPopup();
                if (hosted != null)
                    openPopups.AddOrUpdate(hosted, this);

                parent = ParentOf(openedBy);
                parent?.children.Add(this);
                WatchContent();
                StartPointerAway();
                WatchWindow();
            }

            public void OnClosed(object? sender, EventArgs e)
            {
                foreach (var child in children.ToList())
                    child.Close();

                Stop();
                FocusOpener();
                openedBy = null;
            }

            public void Stop()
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

                if (isOpen())
                    hide();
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

                // A row of the dropdown of a menu bar has the bar item as its logical parent. The popup that shows the row is the parent.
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
                children.SelectMany(child => child.ChildContents().Prepend(child.content()));

            private IEnumerable<Control?> NearParts() => ChildContents().Append(near());

            private void WatchContent()
            {
                UnwatchContent();
                watchedContent = content();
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

            // A press, a drag and a release on a row also raise the click (see PopupPressDrag).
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
