// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Windows.Input;
using Avalonia;
using Avalonia.Data;
using CMiX.UI.Controls.Parts;

namespace CMiX.UI.Controls.Vectors;

public partial class SelectorAxis3 : UserControlCaptioned
{
    public SelectorAxis3()
    {
        InitializeComponent();
    }

    public static readonly StyledProperty<bool> XIsCheckedProperty =
        AvaloniaProperty.Register<SelectorAxis3, bool>(nameof(XIsChecked), true, defaultBindingMode: BindingMode.TwoWay);
    public bool XIsChecked
    {
        get => GetValue(XIsCheckedProperty);
        set => SetValue(XIsCheckedProperty, value);
    }

    public static readonly StyledProperty<bool> YIsCheckedProperty =
        AvaloniaProperty.Register<SelectorAxis3, bool>(nameof(YIsChecked), false, defaultBindingMode: BindingMode.TwoWay);
    public bool YIsChecked
    {
        get => GetValue(YIsCheckedProperty);
        set => SetValue(YIsCheckedProperty, value);
    }

    public static readonly StyledProperty<bool> ZIsCheckedProperty =
        AvaloniaProperty.Register<SelectorAxis3, bool>(nameof(ZIsChecked), false, defaultBindingMode: BindingMode.TwoWay);
    public bool ZIsChecked
    {
        get => GetValue(ZIsCheckedProperty);
        set => SetValue(ZIsCheckedProperty, value);
    }

    public static readonly StyledProperty<ICommand?> XResetCommandProperty =
        AvaloniaProperty.Register<SelectorAxis3, ICommand?>(nameof(XResetCommand));
    public ICommand? XResetCommand
    {
        get => GetValue(XResetCommandProperty);
        set => SetValue(XResetCommandProperty, value);
    }

    public static readonly StyledProperty<ICommand?> YResetCommandProperty =
        AvaloniaProperty.Register<SelectorAxis3, ICommand?>(nameof(YResetCommand));
    public ICommand? YResetCommand
    {
        get => GetValue(YResetCommandProperty);
        set => SetValue(YResetCommandProperty, value);
    }

    public static readonly StyledProperty<ICommand?> ZResetCommandProperty =
        AvaloniaProperty.Register<SelectorAxis3, ICommand?>(nameof(ZResetCommand));
    public ICommand? ZResetCommand
    {
        get => GetValue(ZResetCommandProperty);
        set => SetValue(ZResetCommandProperty, value);
    }
}
