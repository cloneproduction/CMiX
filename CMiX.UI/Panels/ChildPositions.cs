// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using CMiX.UI.AttachedProperties;

namespace CMiX.UI.Panels
{
    // Gives a row of controls their positions: the first and the last visible control take the outer corners.
    // A plain Panel or a plain ContentControl in a row is a slot: it draws nothing, so its content takes its position and its Stitched flag.
    // A column also gives each control its place as the column position: a row inside the control inherits it.
    internal static class ChildPositions
    {
        static ChildPositions()
        {
            PositionedControl.PositionProperty.Changed.AddClassHandler<Control>((slot, _) => PassToContent(slot));
            PositionedControl.StitchedProperty.Changed.AddClassHandler<Control>((slot, _) => PassToContent(slot));
            PositionedControl.ColumnPositionProperty.Changed.AddClassHandler<Control>((slot, _) => PassToContent(slot));
            ContentControl.ContentProperty.Changed.AddClassHandler<ContentControl>((slot, _) => PassToContent(slot));
            StyledElement.ParentProperty.Changed.AddClassHandler<Control>((content, _) => PassToContent(content.Parent as Control));
        }

        public static void Assign(IReadOnlyList<Control> row, ControlPosition first, ControlPosition last)
        {
            var shown = row.Where(child => child.IsVisible).ToList();
            for (int i = 0; i < shown.Count; i++)
            {
                var position = PositionAt(i, shown.Count, first, last);
                PositionedControl.SetPosition(shown[i], position);
                if (first == ControlPosition.Top)
                    PositionedControl.SetColumnPosition(shown[i], position);
                PassToContent(shown[i]);
            }
        }

        // A local value, as for a control of the row: the theme of the content sets a position too, and a local value wins over it.
        private static void PassToContent(Control? slot)
        {
            if (slot is null || !IsSlotInRow(slot))
                return;

            var position = PositionedControl.GetPosition(slot);
            var stitched = PositionedControl.GetStitched(slot);
            var column = PositionedControl.GetColumnPosition(slot);
            foreach (var content in ContentOf(slot))
            {
                PositionedControl.SetPosition(content, position);
                PositionedControl.SetStitched(content, stitched);
                PositionedControl.SetColumnPosition(content, column);
            }
        }

        private static bool IsSlot(Control control) =>
            control.GetType() == typeof(Panel) || control.GetType() == typeof(ContentControl);

        private static bool IsSlotInRow(Control slot)
        {
            if (!IsSlot(slot))
                return false;
            if (slot.Parent is DockPanelPositioned or StackPanelPositioned)
                return true;
            return slot.Parent is Control parent && IsSlotInRow(parent);
        }

        private static IEnumerable<Control> ContentOf(Control slot) => slot switch
        {
            ContentControl { Content: Control content } => [content],
            Panel panel => panel.Children,
            _ => [],
        };

        private static ControlPosition PositionAt(int index, int count, ControlPosition first, ControlPosition last)
        {
            if (count == 1)
                return ControlPosition.All;
            if (index == 0)
                return first;
            if (index == count - 1)
                return last;
            // A middle control of a vertical stack is Middle, of a horizontal row None: the outline keeps different edges.
            return first == ControlPosition.Top ? ControlPosition.Middle : ControlPosition.None;
        }
    }
}
