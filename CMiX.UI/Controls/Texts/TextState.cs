// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;

namespace CMiX.UI.Controls.Texts
{
    // A part that dims itself while it is disabled sets IsDimmed. A text inside it does not dim again.
    public static class TextState
    {
        public static readonly AttachedProperty<bool> IsDimmedProperty =
            AvaloniaProperty.RegisterAttached<Control, bool>("IsDimmed", typeof(TextState), inherits: true);

        public static bool GetIsDimmed(Control control) => control.GetValue(IsDimmedProperty);
        public static void SetIsDimmed(Control control, bool value) => control.SetValue(IsDimmedProperty, value);
    }
}
