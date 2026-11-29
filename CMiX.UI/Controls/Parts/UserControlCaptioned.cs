// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;

namespace CMiX.UI.Controls.Parts
{
    // A UserControl with a Caption. A control with another base class declares its own Caption.
    public class UserControlCaptioned : UserControl, ICaptioned
    {
        public static readonly StyledProperty<string> CaptionProperty =
            AvaloniaProperty.Register<UserControlCaptioned, string>(nameof(Caption), string.Empty, defaultBindingMode: BindingMode.TwoWay);

        public string Caption
        {
            get => GetValue(CaptionProperty);
            set => SetValue(CaptionProperty, value);
        }
    }
}
