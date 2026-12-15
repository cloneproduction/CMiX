// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace CMiX.UI.Controls.Parts
{
    // An icon, then a name: two parts of a content panel.
    public class ContentIconName : TemplatedControl
    {
        public static readonly StyledProperty<string?> IconKeyProperty =
            AvaloniaProperty.Register<ContentIconName, string?>(nameof(IconKey));

        public string? IconKey
        {
            get => GetValue(IconKeyProperty);
            set => SetValue(IconKeyProperty, value);
        }

        public static readonly StyledProperty<IBrush?> IconBrushProperty =
            AvaloniaProperty.Register<ContentIconName, IBrush?>(nameof(IconBrush));

        // The category colour of the icon. Null keeps the icon in the Foreground.
        public IBrush? IconBrush
        {
            get => GetValue(IconBrushProperty);
            set => SetValue(IconBrushProperty, value);
        }

        public static readonly StyledProperty<string?> TextProperty =
            AvaloniaProperty.Register<ContentIconName, string?>(nameof(Text));

        public string? Text
        {
            get => GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }
    }
}
