// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;

namespace CMiX.UI.AttachedProperties
{
    // A hidden row or card sets IsHidden on its RowContent. The control gets the pseudo class :hidden.
    public static class RowState
    {
        public const string HiddenClass = ":hidden";

        public static readonly AttachedProperty<bool> IsHiddenProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("IsHidden", typeof(RowState));

        public static bool GetIsHidden(Control control) => control.GetValue(IsHiddenProperty);
        public static void SetIsHidden(Control control, bool value) => control.SetValue(IsHiddenProperty, value);

        // A row or card under a hidden parent sets it. It goes down to the toggles in the row, and ToggleButtonVisibility fades its eye.
        public static readonly AttachedProperty<bool> IsUnderHiddenParentProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("IsUnderHiddenParent", typeof(RowState), inherits: true);

        public static bool GetIsUnderHiddenParent(Control control) => control.GetValue(IsUnderHiddenParentProperty);
        public static void SetIsUnderHiddenParent(Control control, bool value) => control.SetValue(IsUnderHiddenParentProperty, value);

        static RowState()
        {
            IsHiddenProperty.Changed.AddClassHandler<Control>(OnIsHiddenChanged);
        }

        private static void OnIsHiddenChanged(Control control, AvaloniaPropertyChangedEventArgs e)
        {
            ((IPseudoClasses)control.Classes).Set(HiddenClass, e.GetNewValue<bool>());
        }
    }
}
