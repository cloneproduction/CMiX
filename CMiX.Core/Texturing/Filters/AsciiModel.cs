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
    public record AsciiModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public GenericValueModel<bool> Grayscale { get; set; } = new(false);
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public ModulatableValueModel<float> GridSize { get; set; } = ModulatableValueModel<float>.Of("Grid Size", 0.66f);
        public ModulatableValueModel<float> X { get; set; } = ModulatableValueModel<float>.Of("X", 16.0f);
        public ModulatableValueModel<float> Y { get; set; } = ModulatableValueModel<float>.Of("Y", 16.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
