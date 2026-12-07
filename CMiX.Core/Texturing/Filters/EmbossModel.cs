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
    public record EmbossModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabManagerModel HeightMapSelector { get; set; } = new();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public GenericValueModel<TextureSpace> HeightSpace { get; set; } = new(TextureSpace.Tile);
        public GenericValueModel<Read> HeightRead { get; set; } = new(Shaders.Read.Length);
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of("Amount", 1.0f);
        public ModulatableValueModel<float> Colored { get; set; } = ModulatableValueModel<float>.Of("Colored", 0.0f);
        public ModulatableVector3Model Direction { get; set; } = ModulatableVector3Model.Of(0.0f, -1.0f, 0.0f);
        public ModulatableValueModel<float> Radius { get; set; } = ModulatableValueModel<float>.Of("Radius", 2.065f);
        public ModulatableValueModel<float> Mip { get; set; } = ModulatableValueModel<float>.Of("Mip", 2.09f);
        public ModulatableValueModel<float> Sharpness { get; set; } = ModulatableValueModel<float>.Of("Sharpness", 1.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
