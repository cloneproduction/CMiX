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
    public record SharpenModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of("Amount", 0.5f);
        public GenericValueModel<SharpenCombine> Combine { get; set; } = new(SharpenCombine.Add);
        public GenericValueModel<int> Levels { get; set; } = new(7);
        public ModulatableValueModel<float> Shape { get; set; } = ModulatableValueModel<float>.Of("Shape", 0.5f);
        public ModulatableValueModel<float> Radius { get; set; } = ModulatableValueModel<float>.Of("Radius", 0.0f);
        public ModulatableValueModel<float> Clip { get; set; } = ModulatableValueModel<float>.Of("Clip", 0.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
