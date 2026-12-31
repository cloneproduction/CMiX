// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using CMiX.UI.Menus;
using CMiX.UI.Values;

namespace CMiX.UI.Controls.Toggles;

// A ToggleButton for a model value. It shows a Reset menu while it has a ResetCommand.
public class ToggleButtonCMiX : ToggleButton, IValueText
{
    public static readonly StyledProperty<ICommand?> ResetCommandProperty =
        AvaloniaProperty.Register<ToggleButtonCMiX, ICommand?>(nameof(ResetCommand));
    public ICommand? ResetCommand
    {
        get => GetValue(ResetCommandProperty);
        set => SetValue(ResetCommandProperty, value);
    }

    // The state that the toggle shows in place of IsChecked. When it is null, the toggle shows IsChecked.
    public static readonly StyledProperty<bool?> ShownValueProperty =
        AvaloniaProperty.Register<ToggleButtonCMiX, bool?>(nameof(ShownValue), defaultBindingMode: BindingMode.OneWay);
    public bool? ShownValue
    {
        get => GetValue(ShownValueProperty);
        set => SetValue(ShownValueProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(ToggleButton);

    bool IValueText.CanCopyValueText() => true;

    string IValueText.CopyValueText() => (IsChecked == true).ToString();

    bool IValueText.CanPasteValueText(string? text) => bool.TryParse(text?.Trim(), out _);

    void IValueText.PasteValueText(string? text)
    {
        if (bool.TryParse(text?.Trim(), out var isChecked))
            IsChecked = isChecked;
    }

    public ToggleButtonCMiX()
    {
        ContextMenuGuard.Install(this);
        ValueMenu.Follow(this, ResetCommandProperty);
    }

    // The base class shows each new IsChecked, so the shown state is set again after it.
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsCheckedProperty || change.Property == ShownValueProperty)
            ShowState();
    }

    private void ShowState()
    {
        var shown = ShownValue ?? IsChecked;
        PseudoClasses.Set(":checked", shown == true);
        PseudoClasses.Set(":unchecked", shown == false);
        PseudoClasses.Set(":indeterminate", shown is null);
    }
}
