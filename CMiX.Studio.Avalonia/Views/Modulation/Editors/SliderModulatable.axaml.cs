// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;

namespace CMiX.Studio.Avalonia.Views.Modulation;

// While the value has a modulator and the control is in the window, the slider shows the number that the engine plays.
public partial class SliderModulatable : UserControlLimitedModulatable
{
    static SliderModulatable()
    {
        MinimumProperty.OverrideDefaultValue<SliderModulatable>(0.0);
        MaximumProperty.OverrideDefaultValue<SliderModulatable>(1.0);
    }

    public SliderModulatable()
    {
        InitializeComponent();
        new ModulatorOutputFollower<float>(this, played => slider.ShownValue = played);
    }
}
