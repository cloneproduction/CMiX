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
    public record SiftHSVModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabManagerModel MatchTextureSelector { get; set; } = new();
        public PrefabManagerModel OtherTextureSelector { get; set; } = new();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        public GenericValueModel<string> KeyColor { get; set; } = new("#FFFFFFFF");
        public ModulatableValueModel<float> HueRange { get; set; } = ModulatableValueModel<float>.Of("Hue Range", 1.0f);
        public ModulatableValueModel<float> SaturationRange { get; set; } = ModulatableValueModel<float>.Of("Saturation Range", 1.0f);
        public ModulatableValueModel<float> ValueRange { get; set; } = ModulatableValueModel<float>.Of("Value Range", 1.0f);
        public GenericValueModel<string> MatchColor { get; set; } = new("#FF000000");
        public GenericValueModel<string> OtherColor { get; set; } = new("#FF000000");
        public GenericValueModel<TextureSpace> MatchSpace { get; set; } = new(TextureSpace.Tile);
        public GenericValueModel<TextureSpace> OtherSpace { get; set; } = new(TextureSpace.Tile);
        public ModulatableValueModel<float> MatchAmount { get; set; } = ModulatableValueModel<float>.Of("Match Amount", 1.0f);
        public ModulatableValueModel<float> OtherAmount { get; set; } = ModulatableValueModel<float>.Of("Other Amount", 1.0f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
