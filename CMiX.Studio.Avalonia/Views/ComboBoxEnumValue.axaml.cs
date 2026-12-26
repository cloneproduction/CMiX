// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections;
using Avalonia;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Parts;

namespace CMiX.Studio.Avalonia.Views;

// Edits a GenericValue of any enum with a ComboBoxCaptioned. Its caption is the label of the value (CaptionStyles.axaml).
public partial class ComboBoxEnumValue : UserControlCaptioned
{
    public ComboBoxEnumValue()
    {
        InitializeComponent();
        comboBox.DataContext = null;
    }

    public static readonly StyledProperty<IControl?> ValueProperty =
        AvaloniaProperty.Register<ComboBoxEnumValue, IControl?>(nameof(Value));
    public IControl? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    // The enum values that the list shows greyed out. The user cannot pick them. Null greys out nothing.
    public static readonly StyledProperty<IEnumerable?> DisabledItemsProperty =
        AvaloniaProperty.Register<ComboBoxEnumValue, IEnumerable?>(nameof(DisabledItems));
    public IEnumerable? DisabledItems
    {
        get => GetValue(DisabledItemsProperty);
        set => SetValue(DisabledItemsProperty, value);
    }

    // True when the drop-down has a search field.
    public static readonly StyledProperty<bool> IsSearchableProperty =
        AvaloniaProperty.Register<ComboBoxEnumValue, bool>(nameof(IsSearchable));
    public bool IsSearchable
    {
        get => GetValue(IsSearchableProperty);
        set => SetValue(IsSearchableProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ValueProperty)
            Show(Value);
    }

    // The list comes before the value: the combo box selects only an item that its list holds.
    private void Show(IControl? value)
    {
        if (value is null)
        {
            comboBox.DataContext = null;
            comboBox.ClearValue(SelectorCaptioned.ItemsSourceProperty);
            return;
        }

        comboBox.ItemsSource = Enum.GetValues(EnumTypeOf(value));
        comboBox.DataContext = value;
    }

    // The type argument of the GenericValue: the type of its Value property.
    private static Type EnumTypeOf(IControl value) => value.GetType().GetProperty(nameof(GenericValue<int>.Value))!.PropertyType;
}
