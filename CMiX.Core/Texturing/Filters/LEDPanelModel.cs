// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json.Serialization;
using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    public record class LEDPanelModel : IPrefabModel, ITextureFilterModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public BlendModel Blend { get; set; } = new();
        public Transform2DModel Transform2D { get; set; } = new();
        public GenericValueModel<SampleMode> SampleMode { get; set; } = new(Shaders.SampleMode.Linear);
        public SamplerStateModel SamplerState { get; set; } = new();
        public string PresetName { get; set; }
        [JsonPropertyName("PixelSize")]
        public ModulatableValueModel<float> Size { get; set; } = ModulatableValueModel<float>.Of("Size", 8.0f);
        [JsonPropertyName("MaskStagger")]
        public ModulatableValueModel<float> Stagger { get; set; } = ModulatableValueModel<float>.Of("Stagger", 0.5f);
        public ModulatableValueModel<float> MaskBorder { get; set; } = ModulatableValueModel<float>.Of("Mask Border", 0.9f);
        public ModulatableValueModel<float> MaskIntensity { get; set; } = ModulatableValueModel<float>.Of("Mask Intensity", 1.25f);
        public PrefabManagerModel ModulatorManager { get; set; } = new();
    }
}
