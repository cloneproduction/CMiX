// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;

namespace CMiX.UI.Popups
{
    public class ClosePopupBehavior : Behavior<Popup>
    {
        // The popup closes when the pointer is farther than this from the popup and from the control that opened it.
        public static readonly StyledProperty<double> PointerAwayDistanceProperty =
            AvaloniaProperty.Register<ClosePopupBehavior, double>(nameof(PointerAwayDistance), PointerAwayCloser.DefaultDistance);

        public double PointerAwayDistance
        {
            get => GetValue(PointerAwayDistanceProperty);
            set => SetValue(PointerAwayDistanceProperty, value);
        }

        // False: the pointer going away does not close the popup. A press outside the popup and a click on a button of it still do.
        public static readonly StyledProperty<bool> ClosesOnPointerAwayProperty =
            AvaloniaProperty.Register<ClosePopupBehavior, bool>(nameof(ClosesOnPointerAway), true);

        public bool ClosesOnPointerAway
        {
            get => GetValue(ClosesOnPointerAwayProperty);
            set => SetValue(ClosesOnPointerAwayProperty, value);
        }

        static ClosePopupBehavior()
        {
            ClosesOnPointerAwayProperty.Changed.AddClassHandler<ClosePopupBehavior>((behavior, _) => behavior.UpdateCloser());
        }

        private readonly PointerAwayCloser closer;
        private Control? subscribedChild;

        public ClosePopupBehavior()
        {
            closer = new PointerAwayCloser(
                () => PointerAwayDistance,
                () => ClosesOnPointerAway,
                () => AssociatedObject?.Child,
                // The control that opened the popup can be much wider than the popup.
                () => AssociatedObject?.PlacementTarget ?? AssociatedObject?.Parent as Control,
                ClosePopup);
        }

        protected override void OnAttached()
        {
            base.OnAttached();
            if (AssociatedObject == null)
                return;

            AssociatedObject.Opened += OnOpened;
            AssociatedObject.Closed += OnClosed;
        }

        protected override void OnDetaching()
        {
            base.OnDetaching();
            if (AssociatedObject != null)
            {
                AssociatedObject.Opened -= OnOpened;
                AssociatedObject.Closed -= OnClosed;
            }
            RemoveChildHandlers();
            UnwatchWindow();
            closer.Stop();
        }

        private TopLevel? ParentTopLevel => AssociatedObject == null ? null : TopLevel.GetTopLevel(AssociatedObject);

        private void AddChildHandlers()
        {
            var child = AssociatedObject?.Child;
            if (child == null || subscribedChild != null)
                return;

            subscribedChild = child;
            child.PointerEntered += OnPointerEntered;

            child.AddHandler(Button.ClickEvent, OnChildButtonClick);
        }

        private void RemoveChildHandlers()
        {
            if (subscribedChild == null)
                return;

            subscribedChild.PointerEntered -= OnPointerEntered;
            subscribedChild.RemoveHandler(Button.ClickEvent, OnChildButtonClick);
            subscribedChild = null;
        }

        private void ClosePopup()
        {
            if (AssociatedObject == null)
                return;

            if (AssociatedObject.PlacementTarget is ToggleButton tb)
                tb.IsChecked = false;
            AssociatedObject.IsOpen = false;
        }

        // A popup at a place closes with PopupClose.
        private bool IsGoverned => PopupClose.Governs(AssociatedObject);

        private void OnOpened(object? sender, EventArgs e)
        {
            if (IsGoverned)
                return;

            AddChildHandlers();
            UpdateCloser();
            WatchWindow();
        }

        private Window? watchedWindow;

        // The popup is its own window on top of every other. A click in another application deactivates the window of
        // CMiX, and the popup would stay above that application. So it closes.
        private void WatchWindow()
        {
            if (ParentTopLevel is not Window window || watchedWindow != null)
                return;

            watchedWindow = window;
            window.Deactivated += OnWindowDeactivated;
        }

        private void UnwatchWindow()
        {
            if (watchedWindow == null)
                return;

            watchedWindow.Deactivated -= OnWindowDeactivated;
            watchedWindow = null;
        }

        private void OnWindowDeactivated(object? sender, EventArgs e) => ClosePopup();

        // The closer runs while the popup is open. It starts only while ClosesOnPointerAway is true.
        private void UpdateCloser()
        {
            if (AssociatedObject?.IsOpen == true && !IsGoverned)
                closer.Start(ParentTopLevel);
            else
                closer.Stop();
        }

        private void OnClosed(object? sender, EventArgs e)
        {
            closer.Stop();
            RemoveChildHandlers();
            UnwatchWindow();
            if (IsGoverned)
                return;

            var mainWindow = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
            mainWindow?.Focus();
        }

        // The pointer is back in the content, so the pointer going away closes the popup again.
        private void OnPointerEntered(object? sender, PointerEventArgs e) => UpdateCloser();

        // A click on a button of the popup closes it, also a pick by press, drag and release (see PopupPressDrag).
        private void OnChildButtonClick(object? sender, RoutedEventArgs e)
        {
            if (e.Source is Button and not ToggleButton and not RepeatButton)
                Dispatcher.UIThread.Post(ClosePopup);
        }

        // A press outside ended an edit of the popup (see OutsideClick). Only the next press outside closes the popup.
        internal void EditEndedOutside() => closer.Stop();
    }
}
