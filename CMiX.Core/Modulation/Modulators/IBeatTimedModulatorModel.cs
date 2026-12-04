// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Animations;
using CMiX.Core.BaseControls;

namespace CMiX.Core.Modulation.Modulators
{
    public interface IBeatTimedModulatorModel : IModulatorModel
    {
        EasingModel Easing { get; set; }
        GenericValueModel<int> BeatIndex { get; set; }
        BeatStepsModel BeatSteps { get; set; }
    }
}
