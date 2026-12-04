// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace CMiX.UI.Areas
{
    // The least height of the area that shows the control. The content sets it to the height of its bar.
    public static class AreaLeastHeight
    {
        public static readonly AttachedProperty<double> ValueProperty =
            AvaloniaProperty.RegisterAttached<Control, double>("Value", typeof(AreaLeastHeight));

        public static void SetValue(Control element, double value) => element.SetValue(ValueProperty, value);
        public static double GetValue(Control element) => element.GetValue(ValueProperty);

        static AreaLeastHeight()
        {
            // A new least height changes the least heights of the cells of the panel that shows the control.
            ValueProperty.Changed.AddClassHandler<Control>((control, _) => control.FindAncestorOfType<PanelAreas>()?.ApplyLeastHeights());
        }
    }
}
