// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.UI.Panels;

namespace CMiX.UI.AttachedProperties
{
    public static class PositionedControl
    {
        public static readonly AttachedProperty<ControlPosition> PositionProperty =
            AvaloniaProperty.RegisterAttached<Control, ControlPosition>(
                "Position",
                typeof(PositionedControl),
                ControlPosition.All);

        public static void SetPosition(Control element, ControlPosition value) => element.SetValue(PositionProperty, value);
        public static ControlPosition GetPosition(Control element) => element.GetValue(PositionProperty);

        // True inside a group that is one value: the fields share one line. The panel of the group sets it, the fields inherit it.
        public static readonly AttachedProperty<bool> StitchedProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("Stitched", typeof(PositionedControl), inherits: true);

        public static void SetStitched(Control element, bool value) => element.SetValue(StitchedProperty, value);
        public static bool GetStitched(Control element) => element.GetValue(StitchedProperty);

        // The place of a row in a stitched column. The column sets it on its controls, a row and its controls inherit it.
        public static readonly AttachedProperty<ControlPosition> ColumnPositionProperty =
            AvaloniaProperty.RegisterAttached<Control, ControlPosition>("ColumnPosition", typeof(PositionedControl), ControlPosition.All, inherits: true);

        public static void SetColumnPosition(Control element, ControlPosition value) => element.SetValue(ColumnPositionProperty, value);
        public static ControlPosition GetColumnPosition(Control element) => element.GetValue(ColumnPositionProperty);

        static PositionedControl()
        {
            PositionProperty.Changed.AddClassHandler<Control>(OnPositionChanged);
        }

        private static void OnPositionChanged(Control element, AvaloniaPropertyChangedEventArgs e)
        {
            var position = e.GetNewValue<ControlPosition>();
            var pseudoClasses = (IPseudoClasses)element.Classes;
            pseudoClasses.Set(":position-top", position == ControlPosition.Top);
            pseudoClasses.Set(":position-middle", position == ControlPosition.Middle);
            pseudoClasses.Set(":position-bottom", position == ControlPosition.Bottom);
            pseudoClasses.Set(":position-left", position == ControlPosition.Left);
            pseudoClasses.Set(":position-right", position == ControlPosition.Right);
            pseudoClasses.Set(":position-all", position == ControlPosition.All);
            pseudoClasses.Set(":position-none", position == ControlPosition.None);
        }
    }
}
