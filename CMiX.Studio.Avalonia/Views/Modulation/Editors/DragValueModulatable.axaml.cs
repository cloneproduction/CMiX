// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Views.Modulation;

// While the value has a modulator and the control is in the window, the field shows the number that the engine plays.
public partial class DragValueModulatable : UserControlLimitedModulatable
{
    public DragValueModulatable()
    {
        InitializeComponent();
        new ModulatorOutputFollower<float>(this, played => dragValue.ShownValue = played);
    }
}
