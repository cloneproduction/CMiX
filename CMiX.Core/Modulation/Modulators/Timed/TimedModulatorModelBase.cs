// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Core.Tempo;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Modulation.Modulators;

// The model part that the modulators of TimedModulatorBase share. The JSON keys are fixed.
public abstract record TimedModulatorModelBase : ItemModel
{
    public TimingModel Timing { get; set; } = new();
    public EasingModel Easing { get; set; } = new();
    public GenericValueModel<int> BeatIndex { get; set; } = new(0);

    public GenericValueModel<float> Center { get; set; } = new(0.0f);
    public GenericValueModel<float> Width { get; set; } = new(1.0f);
}
