// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;

namespace CMiX.UI.Controls.Parts
{
    // A caption on the left and any content on the right.
    public class ContentCaptioned : ContentControl, ICaptioned
    {
        public static readonly StyledProperty<string> CaptionProperty =
            AvaloniaProperty.Register<ContentCaptioned, string>(nameof(Caption), string.Empty);

        public string Caption
        {
            get => GetValue(CaptionProperty);
            set => SetValue(CaptionProperty, value);
        }
    }
}
