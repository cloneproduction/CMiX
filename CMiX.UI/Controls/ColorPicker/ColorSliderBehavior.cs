// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Xaml.Interactivity;
using CMiX.UI.Controls.Number;

namespace CMiX.UI.Controls.ColorPicker;

// Gives a slider of a color picker its own color state.
public class ColorSliderBehavior : Behavior<SliderCMiX>, IColorStateStorage
{
    public static readonly StyledProperty<ColorState> ColorStateProperty =
        AvaloniaProperty.Register<ColorSliderBehavior, ColorState>(
            nameof(ColorState), new ColorState(0, 0, 0, 1, 0, 0, 0));
    public ColorState ColorState
    {
        get => GetValue(ColorStateProperty);
        set => SetValue(ColorStateProperty, value);
    }

    public ObservableColor? Color { get; set; }


    static ColorSliderBehavior()
    {
        ColorStateProperty.Changed.AddClassHandler<ColorSliderBehavior>(OnColorStatePropertyChange);
    }


    private static void OnColorStatePropertyChange(ColorSliderBehavior behavior, AvaloniaPropertyChangedEventArgs args)
    {
        behavior.Color?.UpdateEverything();
    }

    protected override void OnAttached()
    {
        base.OnAttached();
        Color = new ObservableColor(this);
    }
}
