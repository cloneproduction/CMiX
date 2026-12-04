// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace CMiX.UI.Positioning
{
    public class UniformGridPositioned : UniformGrid, IPanelPositioned
    {
        public UniformGridPositioned()
        {
            // Avalonia panels have no OnVisualChildrenChanged; the children collection raises changes instead.
            Children.CollectionChanged += (s, e) => UpdateChildPositions();
        }

        private bool IsOneRow(int count) => Rows == 1 || (Rows == 0 && Columns >= count);

        void IPanelPositioned.UpdateChildPositions() => UpdateChildPositions();

        private void UpdateChildPositions()
        {
            var children = Children.OfType<Control>().ToList();
            bool vertical = !IsOneRow(children.Count) && (Columns == 1 || Rows > Columns);
            if (vertical)
                ChildPositions.AssignColumn(children);
            else
                ChildPositions.AssignRow(this, children);
        }

        // One row puts each child between rounded edges, so the row fills its width to the pixel.
        protected override Size ArrangeOverride(Size finalSize)
        {
            var count = 0;
            foreach (var child in Children)
            {
                if (child.IsVisible)
                    count++;
            }

            if (count == 0 || !IsOneRow(count))
                return base.ArrangeOverride(finalSize);

            var cells = Math.Max(count, Columns);
            var cell = (finalSize.Width - ColumnSpacing * (cells - 1)) / cells;
            // Each cell starts one spacing after the rounded end of the cell before, so a stitched row overlaps by exactly one line.
            var index = 0;
            var left = 0.0;
            foreach (var child in Children)
            {
                if (!child.IsVisible)
                    continue;

                var right = Math.Round(index * (cell + ColumnSpacing) + cell);
                child.Arrange(new Rect(left, 0, right - left, finalSize.Height));
                left = right + ColumnSpacing;
                index++;
            }
            return finalSize;
        }
    }
}
