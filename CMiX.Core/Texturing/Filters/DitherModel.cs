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
    public record DitherModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableValueModel<float> Levels { get; set; } = ModulatableValueModel<float>.Of("Levels", 2.0f);
        public ModulatableValueModel<float> Bias { get; set; } = ModulatableValueModel<float>.Of("Bias", 0.5f);
        public ModulatableValueModel<float> Dither { get; set; } = ModulatableValueModel<float>.Of("Dither", 1.0f);
        public ModulatableValueModel<float> DitherNoise { get; set; } = ModulatableValueModel<float>.Of("Dither Noise", 0.0f);
        public ModulatableVector2Model Offset { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableValueModel<float> Softness { get; set; } = ModulatableValueModel<float>.Of("Softness", 0.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
