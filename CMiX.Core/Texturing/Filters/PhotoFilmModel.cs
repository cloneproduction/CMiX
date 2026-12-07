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
    public record PhotoFilmModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public GenericValueModel<string> ColorA { get; set; } = new("#FFFFFFFF");
        public GenericValueModel<string> ColorB { get; set; } = new("#FFFFFFFF");
        public ModulatableValueModel<float> Brightness { get; set; } = ModulatableValueModel<float>.Of("Brightness", 0.1f);
        public ModulatableValueModel<float> Chroma { get; set; } = ModulatableValueModel<float>.Of("Chroma", 1.414f);
        public ModulatableValueModel<float> ChromaGamma { get; set; } = ModulatableValueModel<float>.Of("Chroma Gamma", 1.0f);
        public ModulatableValueModel<float> Gamma { get; set; } = ModulatableValueModel<float>.Of("Gamma", 0.1f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
