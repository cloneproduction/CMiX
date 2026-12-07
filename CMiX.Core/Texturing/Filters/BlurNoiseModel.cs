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
    public record BlurNoiseModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of("Amount", 1.0f);
        public ModulatableValueModel<float> Length { get; set; } = ModulatableValueModel<float>.Of("Length", 0.256f);
        public GenericValueModel<int> Samples { get; set; } = new(32);
        public ModulatableValueModel<float> Size { get; set; } = ModulatableValueModel<float>.Of("Size", 1.0f);
        public ModulatableValueModel<float> Time { get; set; } = ModulatableValueModel<float>.Of("Time", 0.0f);
        public GenericValueModel<string> TintA { get; set; } = new("#FFCBDADA");
        public GenericValueModel<string> TintB { get; set; } = new("#FFFFF9F3");
        public ModulatableValueModel<float> Emboss { get; set; } = ModulatableValueModel<float>.Of("Emboss", 0.5f);
        public ModulatableValueModel<float> Vignette { get; set; } = ModulatableValueModel<float>.Of("Vignette", 0.8f);
        public ModulatableValueModel<float> Gain { get; set; } = ModulatableValueModel<float>.Of("Gain", 1.36f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
