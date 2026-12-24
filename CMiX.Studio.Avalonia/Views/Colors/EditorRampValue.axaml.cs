// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.Core.Colors;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Shell.Editing;

namespace CMiX.Studio.Avalonia.Views.Colors;

// Edits a ramp value with an EditorRamp. The sync of the value lives while the control is in the visual tree.
public partial class EditorRampValue : UserControl
{
    private RampEditSync? rampEditSync;

    public EditorRampValue()
    {
        InitializeComponent();
        editor.DataContext = null;
    }

    public static readonly StyledProperty<GenericValue<Ramp>?> ValueProperty =
        AvaloniaProperty.Register<EditorRampValue, GenericValue<Ramp>?>(nameof(Value));
    public GenericValue<Ramp>? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public static readonly StyledProperty<string> CaptionProperty =
        AvaloniaProperty.Register<EditorRampValue, string>(nameof(Caption), string.Empty);
    public string Caption
    {
        get => GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ValueProperty)
            Rebuild();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Rebuild();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Release();
    }

    private void Rebuild()
    {
        Release();
        var value = Value;
        if (VisualRoot is null || value is null)
            return;

        rampEditSync = new RampEditSync(value);
        editor.DataContext = rampEditSync;
    }

    private void Release()
    {
        editor.DataContext = null;
        rampEditSync?.Dispose();
        rampEditSync = null;
    }
}
