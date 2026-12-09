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
    public record class LEDPanelModel : TextureFilterModel
    {
        [JsonPropertyName("PixelSize")]
        public ModulatableValueModel<float> Size { get; set; } = ModulatableValueModel<float>.Of(8.0f);
        [JsonPropertyName("MaskStagger")]
        public ModulatableValueModel<float> Stagger { get; set; } = ModulatableValueModel<float>.Of(0.5f);
        public ModulatableValueModel<float> MaskBorder { get; set; } = ModulatableValueModel<float>.Of(0.9f);
        public ModulatableValueModel<float> MaskIntensity { get; set; } = ModulatableValueModel<float>.Of(1.25f);
    }
}
