// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;

namespace CMiX.UI.AttachedProperties
{
    // A muted row or card sets IsMuted. Every Category icon inside it goes grey.
    public static class IconState
    {
        public static readonly AttachedProperty<bool> IsMutedProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("IsMuted", typeof(IconState), inherits: true);

        public static bool GetIsMuted(Control control) => control.GetValue(IsMutedProperty);
        public static void SetIsMuted(Control control, bool value) => control.SetValue(IsMutedProperty, value);
    }
}
