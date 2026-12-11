// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Input;
using CMiX.UI.Areas.Tree;

namespace CMiX.UI.Areas
{
    // The edge of a split. Only a left press starts a drag, so a right press can open the Area menu.
    // It has the look and the cursor of a GridSplitter. Its parent is no Grid, so PanelAreas moves it.
    public class GridSplitterEdge : GridSplitter
    {
        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                base.OnPointerPressed(e);
            }
        }

        // The bar follows the direction of the split.
        internal void Turn(SplitDirection direction)
        {
            if (direction == SplitDirection.Horizontal)
            {
                ResizeDirection = GridResizeDirection.Columns;
            }
            else
            {
                ResizeDirection = GridResizeDirection.Rows;
            }
        }
    }
}
