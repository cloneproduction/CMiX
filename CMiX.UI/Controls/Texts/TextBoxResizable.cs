// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using CMiX.UI.Drag;

namespace CMiX.UI.Controls.Texts;

// A text area of two lines. A drag of the grip at its lower edge makes it taller.
[TemplatePart(TextBoxPartName, typeof(TextBox))]
[TemplatePart(GripPartName, typeof(Border))]
public class TextBoxResizable : TemplatedControl
{
    private const string TextBoxPartName = "PART_TextBox";
    private const string GripPartName = "resizeBorder";

    private TextBox? textBox;
    private Border? grip;

    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<TextBoxResizable, string?>(nameof(Text), defaultBindingMode: BindingMode.TwoWay);

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        grip?.RemoveHandler(PointerPressedEvent, OnGripPressed);

        textBox = e.NameScope.Find<TextBox>(TextBoxPartName);
        grip = e.NameScope.Find<Border>(GripPartName);

        grip?.AddHandler(PointerPressedEvent, OnGripPressed, RoutingStrategies.Tunnel);
    }

    private void OnGripPressed(object? sender, PointerPressedEventArgs e)
    {
        if (grip is null || textBox is null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        ResizeDrag.Start(this, grip, textBox, height => height, e);
    }
}
