// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using Avalonia.Input;
using CMiX.UI.Controls.Parts;

namespace CMiX.UI.Controls
{
    // A ComboBox of CMiX. Ctrl and the wheel step the selection, a plain wheel scrolls the panel around.
    public class ComboBoxCMiX : ComboBox
    {
        protected override Type StyleKeyOverride => typeof(ComboBox);

        // Ctrl and the wheel over the closed box step the selection by one item. A plain wheel goes on to the panel around.
        protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
        {
            if (IsDropDownOpen)
            {
                base.OnPointerWheelChanged(e);
                return;
            }

            if (!WheelStepRules.IsStep(e))
                return;

            e.Handled = true;
            if (ItemCount > 0)
                SelectedIndex = WheelStepRules.Next(SelectedIndex, ItemCount, e.Delta.Y);
        }
    }
}
