// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using CMiX.UI.Areas.Layout;
using CMiX.UI.Areas.Tree;
using CMiX.UI.KeyHints;
using CMiX.UI.Values;

namespace CMiX.UI.Areas
{
    // The edge of a split. Only a left press starts a drag, so a right press can open the Area menu.
    // It has the look and the cursor of a GridSplitter. Its parent is no Grid, so PanelAreas moves it.
    public class GridSplitterEdge : GridSplitter
    {
        public static readonly IReadOnlyList<KeyHint> IdleHints = new[]
        {
            new KeyHint(ValueKeyHints.Drag, "resize"),
            new KeyHint(ValueKeyHints.RightClick, "menu"),
        };

        public static readonly IReadOnlyList<KeyHint> DraggingHints = new[]
        {
            new KeyHint(new[] { ValueKeyHints.RightClick, ValueKeyHints.Escape }, "cancel"),
        };

        public GridSplitterEdge()
        {
            ShowIdleHints();
        }

        // The edge is the one writer of its key hints. AreaEdgeDrag calls these methods when a drag starts and ends.
        internal void ShowIdleHints() => KeyHintSource.SetHints(this, IdleHints);

        internal void ShowDraggingHints() => KeyHintSource.SetHints(this, DraggingHints);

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
            ResizeDirection = SplitDirectionAxis.Of(direction).ResizeDirection;
        }
    }
}
