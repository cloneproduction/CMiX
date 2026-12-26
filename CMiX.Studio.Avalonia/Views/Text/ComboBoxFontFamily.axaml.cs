// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.Foundation.BaseControls;
using CMiX.UI.Controls.Parts;

namespace CMiX.Studio.Avalonia.Views.Text;

// Edits the name of a font family with a ComboBoxCaptioned. Its caption is the label of the value (CaptionStyles.axaml).
public partial class ComboBoxFontFamily : UserControlCaptioned
{
    public ComboBoxFontFamily()
    {
        InitializeComponent();
        comboBox.DataContext = null;
    }

    public static readonly StyledProperty<GenericValue<string>?> ValueProperty =
        AvaloniaProperty.Register<ComboBoxFontFamily, GenericValue<string>?>(nameof(Value));
    public GenericValue<string>? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ValueProperty)
            comboBox.DataContext = Value;
    }
}
