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
    public record DisplaceModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabManagerModel TextureSelector { get; set; } = new();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public GenericValueModel<TextureSpace> MapSpace { get; set; } = new(TextureSpace.Tile);
        public GenericValueModel<Read> MapRead { get; set; } = new(Read.Luma);
        public GenericValueModel<DisplaceMode> Mode { get; set; } = new(DisplaceMode.Vector);
        public ModulatableValueModel<float> Neutral { get; set; } = ModulatableValueModel<float>.Of("Neutral", 0.50196f);
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of("Amount", 0.1f);
        public ModulatableValueModel<float> Angle { get; set; } = ModulatableValueModel<float>.Of("Angle", 0.0f);
        public ModulatableValueModel<float> Step { get; set; } = ModulatableValueModel<float>.Of("Step", 1.0f);
        public ModulatableValueModel<float> Chromatic { get; set; } = ModulatableValueModel<float>.Of("Chromatic", 0.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
