// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;

namespace CMiX.UI.AttachedProperties
{
    // A container sets Surface. Every icon button inside it takes that look.
    public static class ButtonLook
    {
        public static readonly AttachedProperty<ButtonSurface> SurfaceProperty =
            AvaloniaProperty.RegisterAttached<Control, ButtonSurface>("Surface", typeof(ButtonLook), ButtonSurface.Flat, inherits: true);

        public static ButtonSurface GetSurface(Control control) => control.GetValue(SurfaceProperty);
        public static void SetSurface(Control control, ButtonSurface value) => control.SetValue(SurfaceProperty, value);
    }
}
