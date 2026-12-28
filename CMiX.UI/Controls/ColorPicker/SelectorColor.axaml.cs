// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.UI.ColorMath;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Menus;
using CMiX.UI.Values;
using CMiX.UI.Wheel;

namespace CMiX.UI.Controls.ColorPicker;

public partial class SelectorColor : UserControlCaptioned, IValueText
{
    public SelectorColor()
    {
        InitializeComponent();

        ContextMenuGuard.Install(this);
        ValueMenu.Follow(this, ResetCommandProperty);
    }

    public static readonly StyledProperty<ICommand?> ResetCommandProperty =
        AvaloniaProperty.Register<SelectorColor, ICommand?>(nameof(ResetCommand));
    public ICommand? ResetCommand
    {
        get => GetValue(ResetCommandProperty);
        set => SetValue(ResetCommandProperty, value);
    }

    // Copy and Paste use the color as #AARRGGBB. A paste also takes #RRGGBB and the name of a color.
    bool IValueText.CanCopyValueText() => true;

    string IValueText.CopyValueText() => ValueText.Format(SelectedColor);

    bool IValueText.CanPasteValueText(string? text) => Color.TryParse(text?.Trim(), out _);

    void IValueText.PasteValueText(string? text)
    {
        if (Color.TryParse(text?.Trim(), out var color))
            SelectedColor = color;
    }

    // Ctrl and the wheel step the HSV value by this part of the range.
    private const double WheelValueStep = 0.05;

    // The last HSV of a wheel step. It keeps the hue and the saturation when the value goes through black.
    private Hsv _wheelHsv;
    private Color _wheelColor;

    // Ctrl and the wheel over the swatch make the color brighter or darker. The popup sends its wheel up to this control, so a wheel from the popup is ignored.
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (!WheelStepRules.IsStepFor(this, e))
            return;

        if (e.Source is not Visual source || !this.IsVisualAncestorOf(source))
            return;

        var color = SelectedColor;
        if (color != _wheelColor)
            _wheelHsv = ColorSpace.RgbToHsv(new Rgb(color.R / 255.0, color.G / 255.0, color.B / 255.0));

        _wheelHsv = _wheelHsv with { V = Math.Clamp(_wheelHsv.V + WheelStepRules.SignedStep(e, WheelValueStep), 0, 1) };
        var rgb = ColorSpace.HsvToRgb(_wheelHsv);
        _wheelColor = Color.FromArgb(color.A, ToByte(rgb.R), ToByte(rgb.G), ToByte(rgb.B));
        SelectedColor = _wheelColor;
        e.Handled = true;
    }

    private static byte ToByte(double channel) => (byte)Math.Round(channel * 255);

    public static readonly StyledProperty<Color> SelectedColorProperty =
        AvaloniaProperty.Register<SelectorColor, Color>(nameof(SelectedColor), Colors.Yellow, defaultBindingMode: BindingMode.TwoWay);
    public Color SelectedColor
    {
        get => GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    // The color as the text of the value.
    public static readonly StyledProperty<string?> HexProperty =
        AvaloniaProperty.Register<SelectorColor, string?>(nameof(Hex), defaultBindingMode: BindingMode.TwoWay);
    public string? Hex
    {
        get => GetValue(HexProperty);
        set => SetValue(HexProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == HexProperty)
            ShowHex();
        else if (change.Property == SelectedColorProperty)
            WriteHex();
    }

    // A text that is no color keeps the last color.
    private void ShowHex()
    {
        if (Color.TryParse(Hex, out var color))
            SetCurrentValue(SelectedColorProperty, color);
    }

    // A text of the same color stays as it is, such as White for #FFFFFFFF.
    private void WriteHex()
    {
        if (Color.TryParse(Hex, out var color) && color == SelectedColor)
            return;

        SetCurrentValue(HexProperty, ValueText.Format(SelectedColor));
    }
}
