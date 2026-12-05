// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.LogicalTree;
using CMiX.UI.Popups.Frames;

namespace CMiX.UI.Popups.Placement
{
    // Gives a control the place of its tooltip when it gets a tip (the rule is in docs/DEVELOPMENT.md).
    public static class ToolTipDefaults
    {
        public const double Gap = 8;

        // The distance from the start of the card to the pointer, so the tip is never at a corner of the card.
        public const double PointerAlign = 24;

        private static bool applied;

        // The place of the tooltip, on its control.
        private static readonly AttachedProperty<Follower?> FollowerProperty =
            AvaloniaProperty.RegisterAttached<Control, Follower?>("Follower", typeof(ToolTipDefaults));

        // The side of the control where its tooltip opens. Top and bottom tooltips follow the pointer in x. Left and right tooltips follow it in y.
        public static readonly AttachedProperty<PopupSide> SideProperty =
            AvaloniaProperty.RegisterAttached<Control, PopupSide>("Side", typeof(ToolTipDefaults), PopupSide.Bottom);

        public static void SetSide(Control control, PopupSide value) => control.SetValue(SideProperty, value);
        public static PopupSide GetSide(Control control) => control.GetValue(SideProperty);

        // The theme calls this when it is made. A second call does nothing.
        public static void Apply()
        {
            if (applied)
                return;

            applied = true;
            ToolTip.TipProperty.Changed.AddClassHandler<Control>((control, e) =>
            {
                if (e.NewValue != null)
                    Place(control);
            });
            SideProperty.Changed.AddClassHandler<Control>((control, _) =>
            {
                control.GetValue(FollowerProperty)?.Refresh();
            });
            InputElement.PointerEnteredEvent.AddClassHandler<ToolTip>((toolTip, _) => Close(toolTip));
            InputElement.PointerPressedEvent.AddClassHandler<ToolTip>((toolTip, _) => Close(toolTip), handledEventsToo: true);
        }

        // The control of a tooltip is the target of the popup that holds the tooltip.
        internal static Control? ControlOf(StyledElement part) => part.FindLogicalAncestorOfType<Popup>()?.PlacementTarget;

        // A tooltip never covers its own control, so the pointer on a tooltip has left the control. Avalonia keeps a tooltip open while
        // the pointer is on it, and the tooltip then blocks the control under it. The tooltip closes, and the next move and the click go
        // to that control.
        private static void Close(ToolTip toolTip)
        {
            if (ControlOf(toolTip) is { } control)
                ToolTip.SetIsOpen(control, false);
        }

        // The place of the tooltip of a control, or null when the control has none. A test reads it.
        internal static ToolTipAnchoring? AnchoringOf(Control control) => control.GetValue(FollowerProperty)?.Anchoring;

        // Makes the tooltip of a control follow the rule, once. A control with its own placement keeps it.
        public static void Place(Control control)
        {
            if (control.GetValue(FollowerProperty) != null || control.IsSet(ToolTip.PlacementProperty))
                return;

            control.SetValue(FollowerProperty, new Follower(control));
        }

        // The place of the tooltip of one control. It listens to the pointer on the control and updates the point that the card follows.
        private sealed class Follower
        {
            private readonly Control control;
            private readonly ToolTipAnchoring anchoring;

            public ToolTipAnchoring Anchoring => anchoring;

            public Follower(Control control)
            {
                this.control = control;
                anchoring = ToolTipAnchoring.Use(control);
                anchoring.Gap = Gap;
                anchoring.AlignOffset = PointerAlign;
                anchoring.Placed += result => ToolTipCard.SetResult(control, result);
                Refresh();

                control.PointerEntered += OnPointer;
                control.AddHandler(InputElement.PointerMovedEvent, OnPointer, Avalonia.Interactivity.RoutingStrategies.Bubble, handledEventsToo: true);
            }

            public void Refresh() => anchoring.Side = GetSide(control);

            private bool Vertical => anchoring.Side is PopupSide.Top or PopupSide.Bottom;

            // The point that the tooltip follows is the pointer as the tooltip opens. It follows the pointer until it opens, then it stays
            // where it opened, so it never moves under the pointer while the user reads it.
            private void OnPointer(object? sender, PointerEventArgs e)
            {
                if (ToolTip.GetIsOpen(control) || TopLevel.GetTopLevel(control) is not { } top)
                    return;

                var point = e.GetPosition(top);
                anchoring.Along = Vertical ? point.X : point.Y;
            }
        }
    }
}
