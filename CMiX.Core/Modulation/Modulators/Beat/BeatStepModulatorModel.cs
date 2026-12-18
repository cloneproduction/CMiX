// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tempo;

namespace CMiX.Core.Modulation.Modulators
{
    public record BeatStepModulatorModel : BeatTimedModulatorModelBase
    {
        public BeatStepsModel BeatSteps { get; set; } = new();
        public PrefabManagerModel StepManager { get; set; } = new();
    }
}
