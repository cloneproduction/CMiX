// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Language;

namespace CMiX.UI.Controls.Buttons;

// A Button whose Caption is its label. A Content that is set on its own replaces the Caption.
public class ButtonCaptioned : Button, ICaptioned
{
    private IDisposable? captionBinding;

    static ButtonCaptioned()
    {
        CaptionProperty.Changed.AddClassHandler<ButtonCaptioned>((button, e) => button.ShowCaption());
    }

    public static readonly StyledProperty<string> CaptionProperty =
        AvaloniaProperty.Register<ButtonCaptioned, string>(nameof(Caption), string.Empty, defaultBindingMode: BindingMode.TwoWay);

    public string Caption
    {
        get => GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    // The priority Style is lower than a Content that is set on its own.
    private void ShowCaption()
    {
        captionBinding?.Dispose();

        var binding = UiText.Binding(Caption);
        binding.Priority = BindingPriority.Style;
        captionBinding = Bind(ContentProperty, binding);
    }
}
