// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using CMiX.UI.Modes;

namespace CMiX.UI.Drag
{
    // Gives the state of the pressed toggle of a ToggleDrag.Group to each toggle of the group that the drag passes over. Install it once on a window.
    public class ToggleDragBehavior : Behavior<Control>
    {
        // The pointer is checked at least every few pixels, so a fast move does not skip an entry.
        private const double SampleStep = 6.0;

        private ToggleButton? first;
        private string? group;
        private bool paintValue;
        private Point last;
        private Stroke? stroke;

        // Opens one scope before the first toggle changes. A right press or Escape cancels the stroke.
        public Func<IStrokeScope?>? BeginStroke { get; set; }

        public bool IsStroking => stroke is not null;

        protected override void OnAttached()
        {
            base.OnAttached();
            if (AssociatedObject is null)
                return;

            AssociatedObject.AddHandler(InputElement.PointerPressedEvent, OnPressed, RoutingStrategies.Tunnel);
            AssociatedObject.AddHandler(InputElement.PointerMovedEvent, OnMoved, RoutingStrategies.Bubble, true);
            AssociatedObject.AddHandler(InputElement.PointerReleasedEvent, OnReleased, RoutingStrategies.Bubble, true);
        }

        protected override void OnDetaching()
        {
            stroke?.CommitMode();
            if (AssociatedObject is not null)
            {
                AssociatedObject.RemoveHandler(InputElement.PointerPressedEvent, OnPressed);
                AssociatedObject.RemoveHandler(InputElement.PointerMovedEvent, OnMoved);
                AssociatedObject.RemoveHandler(InputElement.PointerReleasedEvent, OnReleased);
            }

            base.OnDetaching();
        }

        // The press is not handled here: the button toggles on it, and the other handlers of the window see it as before.
        // A right press is left to the PressEndsMode of the stroke, which cancels it.
        private void OnPressed(object? sender, PointerPressedEventArgs e)
        {
            if (AssociatedObject is null || e.GetCurrentPoint(AssociatedObject).Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed)
                return;

            stroke?.CommitMode();

            if (GroupButtonAt(e.Source as Visual, null) is not { } button)
                return;

            first = button;
            group = ToggleDrag.GetGroup(button);
            paintValue = !(button.IsChecked ?? false);
            last = e.GetPosition(AssociatedObject);
            button.PointerCaptureLost += OnFirstCaptureLost;
            stroke = Stroke.Start(this, AssociatedObject, BeginStroke?.Invoke());
            stroke.Keep(button, !paintValue);
        }

        private void OnMoved(object? sender, PointerEventArgs e)
        {
            if (stroke is null || AssociatedObject is null)
                return;

            if (!e.GetCurrentPoint(AssociatedObject).Properties.IsLeftButtonPressed)
            {
                stroke.CommitMode();
                return;
            }

            var point = e.GetPosition(AssociatedObject);
            var distance = point - last;
            var steps = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(distance.X * distance.X + distance.Y * distance.Y) / SampleStep));
            for (var step = 1; step <= steps; step++)
                Paint(last + distance * ((double)step / steps));

            last = point;
        }

        private void OnReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (e.InitialPressMouseButton == MouseButton.Left)
                stroke?.CommitMode();
        }

        private void OnFirstCaptureLost(object? sender, PointerCaptureLostEventArgs e) => stroke?.CommitMode();

        // Sets the button at the point to the painted state. The first button is not touched: the press did it.
        private void Paint(Point point)
        {
            if (AssociatedObject is not IInputElement root || stroke is null)
                return;

            if (GroupButtonAt(root.InputHitTest(point) as Visual, group) is { } button
                && !ReferenceEquals(button, first)
                && button.IsChecked != paintValue)
            {
                stroke.Keep(button, button.IsChecked);
                button.IsChecked = paintValue;
            }
        }

        // The toggle button with a group that holds the visual. With a group name, only a button of that group counts.
        private static ToggleButton? GroupButtonAt(Visual? visual, string? onlyGroup)
        {
            for (var current = visual; current is not null; current = current.GetVisualParent())
            {
                if (current is not ToggleButton button)
                    continue;

                var buttonGroup = ToggleDrag.GetGroup(button);
                if (string.IsNullOrEmpty(buttonGroup) || !button.IsEffectivelyEnabled)
                    return null;

                return onlyGroup is null || buttonGroup == onlyGroup ? button : null;
            }

            return null;
        }

        private void ClearStroke()
        {
            if (first is not null)
                first.PointerCaptureLost -= OnFirstCaptureLost;
            first = null;
            group = null;
            stroke = null;
        }

        // One stroke. It keeps the old state of each button it changed. A commit disposes the scope. A cancel puts back the old states and reverts the scope.
        private sealed class Stroke : IModeTemporary
        {
            private readonly ToggleDragBehavior behavior;
            private readonly IStrokeScope? scope;
            private readonly Dictionary<ToggleButton, bool?> oldStates = new();
            private PressEndsMode? pressEnds;
            private bool ended;

            private Stroke(ToggleDragBehavior behavior, IStrokeScope? scope)
            {
                this.behavior = behavior;
                this.scope = scope;
            }

            public static Stroke Start(ToggleDragBehavior behavior, Control owner, IStrokeScope? scope)
            {
                var stroke = new Stroke(behavior, scope);
                stroke.pressEnds = PressEndsMode.StartTakingClick(owner, stroke);
                return stroke;
            }

            public bool IsInMode => !ended;

            public void Keep(ToggleButton button, bool? oldState) => oldStates.TryAdd(button, oldState);

            public void CommitMode()
            {
                if (ended)
                    return;

                End();
                scope?.Dispose();
            }

            public void CancelMode()
            {
                if (ended)
                    return;

                foreach (var (button, oldState) in oldStates)
                    button.IsChecked = oldState;
                End();
                scope?.Revert();
            }

            private void End()
            {
                ended = true;
                pressEnds?.Dispose();
                pressEnds = null;
                behavior.ClearStroke();
            }
        }
    }
}
