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
    public record SetAlphaModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabManagerModel TextureSelector { get; set; } = new();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public GenericValueModel<TextureSpace> AlphaFromSpace { get; set; } = new(TextureSpace.Tile);
        public GenericValueModel<Read> Read { get; set; } = new(Shaders.Read.Red);
        public ModulatableValueModel<float> Invert { get; set; } = ModulatableValueModel<float>.Of("Invert", 0.0f);
        public ModulatableValueModel<float> Opacity { get; set; } = ModulatableValueModel<float>.Of("Opacity", 1.0f);
        public GenericValueModel<AlphaBlend> AlphaBlend { get; set; } = new(Shaders.AlphaBlend.Normal);
        public ModulatableValueModel<float> Premultiply { get; set; } = ModulatableValueModel<float>.Of("Premultiply", 0.0f);
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
