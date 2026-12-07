// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    public record LensModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public string PresetName { get; set; }
        public ModulatableVector2Model Center { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableValueModel<float> Radius { get; set; } = ModulatableValueModel<float>.Of("Radius", 0.5f);
        public ModulatableValueModel<float> Softness { get; set; } = ModulatableValueModel<float>.Of("Softness", 0.5f);
        public ModulatableValueModel<float> Twirl { get; set; } = ModulatableValueModel<float>.Of("Twirl", 0.0f);
        public ModulatableVector2Model Magnify { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableValueModel<float> Polar { get; set; } = ModulatableValueModel<float>.Of("Polar", 0.0f);
        public ModulatableValueModel<float> Rings { get; set; } = ModulatableValueModel<float>.Of("Rings", 0.0f);
        public ModulatableValueModel<float> RingCount { get; set; } = ModulatableValueModel<float>.Of("Ring Count", 8.0f);
        public ModulatableValueModel<float> RingPhase { get; set; } = ModulatableValueModel<float>.Of("Ring Phase", 0.0f);
        public ModulatableValueModel<float> Angle { get; set; } = ModulatableValueModel<float>.Of("Angle", 0.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
