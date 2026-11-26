// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace CMiX.UI.Panels
{
    public class UniformGridPositioned : UniformGrid
    {
        public UniformGridPositioned()
        {
            // Avalonia panels have no OnVisualChildrenChanged; the children collection raises changes instead.
            Children.CollectionChanged += (s, e) => UpdateChildPositions();
        }

        private List<Control> VisibleChildren() => Children.Where(child => child.IsVisible).ToList();

        private bool IsOneRow(int count) => Rows == 1 || (Rows == 0 && Columns >= count);

        private void UpdateChildPositions()
        {
            var children = Children.OfType<Control>().ToList();
            bool vertical = !IsOneRow(children.Count) && (Columns == 1 || Rows > Columns);
            ChildPositions.Assign(
                children,
                vertical ? ControlPosition.Top : ControlPosition.Left,
                vertical ? ControlPosition.Bottom : ControlPosition.Right);
        }

        // One row puts each child between rounded edges, so the row fills its width to the pixel.
        protected override Size ArrangeOverride(Size finalSize)
        {
            var children = VisibleChildren();
            if (children.Count == 0 || !IsOneRow(children.Count))
                return base.ArrangeOverride(finalSize);

            var cells = Math.Max(children.Count, Columns);
            var cell = (finalSize.Width - ColumnSpacing * (cells - 1)) / cells;
            for (int i = 0; i < children.Count; i++)
            {
                var left = Math.Round(i * (cell + ColumnSpacing));
                var right = Math.Round(i * (cell + ColumnSpacing) + cell);
                children[i].Arrange(new Rect(left, 0, right - left, finalSize.Height));
            }
            return finalSize;
        }
    }
}
