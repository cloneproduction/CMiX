// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;

namespace CMiX.Studio.Avalonia.Views.Modulation;

// While the value has a modulator and the control is in the window, the field shows the number that the engine plays.
public partial class DragValueIntegerModulatable : UserControlLimitedModulatable
{
    static DragValueIntegerModulatable()
    {
        MinimumProperty.OverrideDefaultValue<DragValueIntegerModulatable>(1.0);
    }

    public DragValueIntegerModulatable()
    {
        InitializeComponent();
        new ModulatorOutputFollower<int>(this, played => dragValue.ShownValue = played);
    }
}
