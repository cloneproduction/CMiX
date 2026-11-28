// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using CMiX.UI.AttachedProperties;

namespace CMiX.UI.Panels
{
    public class UniformGridPositioned : UniformGrid
    {
        public UniformGridPositioned()
        {
            // Avalonia panels have no OnVisualChildrenChanged; the children collection raises changes instead.
            Children.CollectionChanged += (s, e) => UpdateChildPositions();
        }

        private bool IsOneRow(int count) => Rows == 1 || (Rows == 0 && Columns >= count);

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == PositionedControl.PositionProperty)
                UpdateChildPositions();
        }

        private void UpdateChildPositions()
        {
            var children = Children.OfType<Control>().ToList();
            bool vertical = !IsOneRow(children.Count) && (Columns == 1 || Rows > Columns);
            if (vertical)
                ChildPositions.AssignColumn(children);
            else
                ChildPositions.AssignRow(children, PositionedControl.GetPosition(this));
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
            var index = 0;
            foreach (var child in Children)
            {
                if (!child.IsVisible)
                    continue;

                var left = Math.Round(index * (cell + ColumnSpacing));
                var right = Math.Round(index * (cell + ColumnSpacing) + cell);
                child.Arrange(new Rect(left, 0, right - left, finalSize.Height));
                index++;
            }
            return finalSize;
        }
    }
}
