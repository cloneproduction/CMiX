// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using Avalonia.Input;

namespace CMiX.UI.Areas
{
    // The edge between the two cells of a split. Only a left press starts a drag, so a right press can open the Area Options.
    public class GridSplitterEdge : GridSplitter
    {
        protected override Type StyleKeyOverride => typeof(GridSplitter);

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                return;
            }

            base.OnPointerPressed(e);
        }
    }
}
