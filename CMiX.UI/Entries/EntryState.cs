// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;

namespace CMiX.UI.Entries
{
    // A hidden entry or card sets IsHidden on its EntryContent. The control gets the pseudo class :hidden.
    public static class EntryState
    {
        public const string HiddenClass = ":hidden";

        public static readonly AttachedProperty<bool> IsHiddenProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("IsHidden", typeof(EntryState));

        public static bool GetIsHidden(Control control) => control.GetValue(IsHiddenProperty);
        public static void SetIsHidden(Control control, bool value) => control.SetValue(IsHiddenProperty, value);

        // An entry or card under a hidden parent sets it. It goes down to the toggles in the entry, and ToggleButtonVisibility fades its eye.
        public static readonly AttachedProperty<bool> IsUnderHiddenParentProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("IsUnderHiddenParent", typeof(EntryState), inherits: true);

        public static bool GetIsUnderHiddenParent(Control control) => control.GetValue(IsUnderHiddenParentProperty);
        public static void SetIsUnderHiddenParent(Control control, bool value) => control.SetValue(IsUnderHiddenParentProperty, value);

        static EntryState()
        {
            IsHiddenProperty.Changed.AddClassHandler<Control>(OnIsHiddenChanged);
        }

        private static void OnIsHiddenChanged(Control control, AvaloniaPropertyChangedEventArgs e)
        {
            ((IPseudoClasses)control.Classes).Set(HiddenClass, e.GetNewValue<bool>());
        }
    }
}
