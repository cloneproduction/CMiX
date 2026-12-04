// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Animations;
using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Modulation.Modulators
{
    public record BeatStepModulatorModel : IPrefabModel, IBeatTimedModulatorModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public EasingModel Easing { get; set; } = new();
        public GenericValueModel<int> BeatIndex { get; set; } = new(0);
        public BeatStepsModel BeatSteps { get; set; } = new();
        public PrefabManagerModel StepManager { get; set; } = new();

        public GenericValueModel<float> Center { get; set; } = new(0.0f);
        public GenericValueModel<float> Width { get; set; } = new(1.0f);
    }
}
