// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Converters;

namespace CMiX.UI.Panels
{
    // Gives a row of controls their positions: the first and the last visible control take the outer corners.
    // A plain Panel or a plain ContentControl in a row is a slot: it draws nothing, so its content takes its position and its Stitched flag.
    // A column also gives each control its place as the column position: a row inside the control inherits it.
    internal static class ChildPositions
    {
        static ChildPositions()
        {
            PositionedControl.PositionProperty.Changed.AddClassHandler<Control>((control, _) => OnPositionChanged(control));
            PositionedControl.StitchedProperty.Changed.AddClassHandler<Control>((slot, _) => PassToContent(slot));
            PositionedControl.ColumnPositionProperty.Changed.AddClassHandler<Control>((slot, _) => PassToContent(slot));
            ContentControl.ContentProperty.Changed.AddClassHandler<ContentControl>((slot, _) => PassToContent(slot));
            StyledElement.ParentProperty.Changed.AddClassHandler<Control>((content, _) => PassToContent(content.Parent as Control));
            Visual.IsVisibleProperty.Changed.AddClassHandler<Control>((child, _) => (child.GetVisualParent() as IPanelPositioned)?.UpdateChildPositions());
            StackPanel.SpacingProperty.Changed.AddClassHandler<StackPanelPositioned>((row, _) => UpdateInnerPanels(row));
            DockPanel.HorizontalSpacingProperty.Changed.AddClassHandler<DockPanelPositioned>((row, _) => UpdateInnerPanels(row));
            UniformGrid.ColumnSpacingProperty.Changed.AddClassHandler<UniformGridPositioned>((row, _) => UpdateInnerPanels(row));
            InputElement.IsPointerOverProperty.Changed.AddClassHandler<Control>((child, _) => RaiseWhenActive(child));
            InputElement.IsKeyboardFocusWithinProperty.Changed.AddClassHandler<Control>((child, _) => RaiseWhenActive(child));
        }

        // A slot passes its new position to its content. A panel passes it to its children.
        private static void OnPositionChanged(Control control)
        {
            PassToContent(control);
            (control as IPanelPositioned)?.UpdateChildPositions();
        }

        // The controls of a stitched panel overlap by one line. The control under the pointer or with the focus draws above its neighbours, so its line is whole.
        private static void RaiseWhenActive(Control child)
        {
            if (child.GetVisualParent() is not IPanelPositioned)
                return;

            if (child.IsPointerOver || child.IsKeyboardFocusWithin)
                child.ZIndex = 1;
            else
                child.ZIndex = 0;
        }

        // The gap of a row decides whether a panel inside it takes its outer place.
        private static void UpdateInnerPanels(Panel row)
        {
            foreach (var child in row.Children)
                (child as IPanelPositioned)?.UpdateChildPositions();
        }

        // The row keeps only the outer sides of the place of its panel. A vertical place reaches the controls as the inherited column position.
        public static void AssignRow(Panel panel, IReadOnlyList<Control> row)
        {
            var outer = OuterPlaceOf(panel);
            var shown = row.Where(child => child.IsVisible).ToList();
            for (int i = 0; i < shown.Count; i++)
                PositionedControl.SetPosition(shown[i], ControlPositionRules.PlaceInRow(outer, i, shown.Count));
        }

        // A row with a gap is not joined: a panel inside it keeps all its outer sides.
        private static ControlPosition OuterPlaceOf(Panel panel)
        {
            if (panel.GetVisualParent() is Panel parent && HasGap(parent))
                return ControlPosition.All;
            return PositionedControl.GetPosition(panel);
        }

        private static bool HasGap(Panel parent) => parent switch
        {
            StackPanelPositioned stack => stack.Spacing > 0,
            DockPanelPositioned dock => dock.HorizontalSpacing > 0,
            UniformGridPositioned grid => grid.ColumnSpacing > 0,
            _ => false,
        };

        public static void AssignColumn(IReadOnlyList<Control> column)
        {
            var shown = column.Where(child => child.IsVisible).ToList();
            for (int i = 0; i < shown.Count; i++)
            {
                var position = PlaceInColumn(i, shown.Count);
                PositionedControl.SetPosition(shown[i], position);
                PositionedControl.SetColumnPosition(shown[i], position);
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

        private static ControlPosition PlaceInColumn(int index, int count)
        {
            if (count == 1)
                return ControlPosition.All;
            if (index == 0)
                return ControlPosition.Top;
            if (index == count - 1)
                return ControlPosition.Bottom;
            return ControlPosition.Middle;
        }
    }
}
