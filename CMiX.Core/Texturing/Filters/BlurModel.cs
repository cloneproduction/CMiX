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
    public record BlurModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of("Amount", 0.0f);
        public ModulatableValueModel<float> Radius { get; set; } = ModulatableValueModel<float>.Of("Radius", 0.0f);
        public GenericValueModel<int> Samples { get; set; } = new(32);
        public ModulatableValueModel<float> Mip { get; set; } = ModulatableValueModel<float>.Of("Mip", 0.0f);
        public ModulatableValueModel<float> Reduce { get; set; } = ModulatableValueModel<float>.Of("Reduce", 0.0f);
        public GenericValueModel<ReduceBy> ReduceBy { get; set; } = new(Shaders.ReduceBy.Channel);
        public GenericValueModel<Read> Read { get; set; } = new(Shaders.Read.Luma);
        public ModulatableValueModel<float> Softness { get; set; } = ModulatableValueModel<float>.Of("Softness", 1.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
