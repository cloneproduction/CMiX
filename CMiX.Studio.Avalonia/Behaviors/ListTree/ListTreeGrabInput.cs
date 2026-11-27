// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Parts;

namespace CMiX.Studio.Avalonia.Behaviors.ListTree
{
    // The input of the window during a grab. It takes every click and every key.
    internal sealed class ListTreeGrabInput : ListTreeBehavior
    {
        private TopLevel? top;
        private PressEndsMode? press;

        private ListTreeGrab Grab => Part<ListTreeGrab>();

        private ListTreeDragSession Session => Part<ListTreeDragSession>();

        protected override void OnUnwatch() => DetachFromWindow();

        public void AttachToWindow(TopLevel window)
        {
            top = window;
            Context.InputOwner = ListTreeInputOwner.Grab;
            window.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
            window.AddHandler(InputElement.PointerMovedEvent, OnPointerMoved, RoutingStrategies.Tunnel);
            press = PressEndsMode.StartTakingClick(Context.Owner, Grab);
            window.AddHandler(InputElement.PointerWheelChangedEvent, OnPointerWheel, RoutingStrategies.Tunnel);
            window.AddHandler(InputElement.GotFocusEvent, OnGotFocus, RoutingStrategies.Bubble, handledEventsToo: true);
            if (window is WindowBase windowBase)
                windowBase.Deactivated += OnDeactivated;
            if (window is Window closable)
                closable.Closed += OnDeactivated;
        }

        public void DetachFromWindow()
        {
            if (top is not { } window)
                return;

            window.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
            window.RemoveHandler(InputElement.PointerMovedEvent, OnPointerMoved);
            press?.Dispose();
            press = null;
            window.RemoveHandler(InputElement.PointerWheelChangedEvent, OnPointerWheel);
            window.RemoveHandler(InputElement.GotFocusEvent, OnGotFocus);
            if (window is WindowBase windowBase)
                windowBase.Deactivated -= OnDeactivated;
            if (window is Window closable)
                closable.Closed -= OnDeactivated;
            top = null;
            Context.InputOwner = ListTreeInputOwner.None;
        }

        private void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (!Grab.IsGrabbing)
                return;

            switch (e.Key)
            {
                case Key.Up when e.KeyModifiers == KeyModifiers.None:
                    Grab.StepUp();
                    e.Handled = true;
                    break;
                case Key.Down when e.KeyModifiers == KeyModifiers.None:
                    Grab.StepDown();
                    e.Handled = true;
                    break;
                case Key.Enter:
                    Grab.Confirm();
                    e.Handled = true;
                    break;
                case Key.Escape:
                    Grab.Cancel();
                    e.Handled = true;
                    break;
                case Key.E:
                    // Tree.Expand goes on to the key binding.
                    break;
                default:
                    // Another key would change the rows under the grab.
                    e.Handled = true;
                    break;
            }
        }

        private void OnPointerMoved(object? sender, PointerEventArgs e)
        {
            if (Grab.IsGrabbing)
                Grab.TrackPointer(e.GetPosition(Context.Scroller));
        }

        private void OnPointerWheel(object? sender, PointerWheelEventArgs e)
        {
            if (!Grab.IsGrabbing)
                return;

            Session.ScrollByWheel(e);
        }

        private void OnGotFocus(object? sender, GotFocusEventArgs e)
        {
            var owner = Context.Owner;
            if (Grab.IsGrabbing && e.Source is Visual focused && !ReferenceEquals(focused, owner) && !owner.IsVisualAncestorOf(focused))
                Grab.Cancel();
        }

        private void OnDeactivated(object? sender, EventArgs e) => Grab.DetachFromWindow();
    }
}
