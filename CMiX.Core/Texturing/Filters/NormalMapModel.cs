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
    public record NormalMapModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public GenericValueModel<Read> Read { get; set; } = new(Shaders.Read.Luma);
        public ModulatableValueModel<float> Strength { get; set; } = ModulatableValueModel<float>.Of("Strength", 2.0f);
        public ModulatableValueModel<float> Radius { get; set; } = ModulatableValueModel<float>.Of("Radius", 1.0f);
        public ModulatableValueModel<float> Shape { get; set; } = ModulatableValueModel<float>.Of("Shape", 0.0f);
        public ModulatableValueModel<float> FlipY { get; set; } = ModulatableValueModel<float>.Of("Flip Y", 1.0f);
        public ModulatableValueModel<float> Mip { get; set; } = ModulatableValueModel<float>.Of("Mip", 0.0f);
        public GenericValueModel<int> Levels { get; set; } = new(3);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
