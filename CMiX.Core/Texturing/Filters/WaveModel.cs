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
    public record WaveModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableVector2Model Amplitude { get; set; } = ModulatableVector2Model.Of(0.178f, 0.0f);
        public ModulatableVector2Model Frequency { get; set; } = ModulatableVector2Model.Of(0.788f, 0.0f);
        public ModulatableVector2Model Phase { get; set; } = ModulatableVector2Model.Of(-0.315f, 0.0f);
        public ModulatableValueModel<float> Angle { get; set; } = ModulatableValueModel<float>.Of("Angle", -0.25f);
        public ModulatableValueModel<float> Direction { get; set; } = ModulatableValueModel<float>.Of("Direction", 0.0f);
        public ModulatableValueModel<float> Sharpness { get; set; } = ModulatableValueModel<float>.Of("Sharpness", 0.0f);
        public ModulatableValueModel<float> Skew { get; set; } = ModulatableValueModel<float>.Of("Skew", 0.0f);
        public GenericValueModel<int> Octaves { get; set; } = new(1);
        public ModulatableValueModel<float> OctaveScale { get; set; } = ModulatableValueModel<float>.Of("Octave Scale", 0.5f);
        public ModulatableValueModel<float> Noise { get; set; } = ModulatableValueModel<float>.Of("Noise", 0.0f);
        public ModulatableValueModel<float> NoiseScale { get; set; } = ModulatableValueModel<float>.Of("Noise Scale", 4.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
