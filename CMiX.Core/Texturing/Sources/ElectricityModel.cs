// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    public record ElectricityModel : TextureSourceShaderModel
    {
        public ElectricityModel()
        {
            TextureResolution = new() { Resolution = new(512, 512) };
        }

        public ModulatableValueModel<float> Scale { get; set; } = ModulatableValueModel<float>.Of(128.0f);
        public ModulatableValueModel<float> Time { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Seed { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Height { get; set; } = ModulatableValueModel<float>.Of(0.25f);
        public ModulatableValueModel<float> VertexNoise { get; set; } = ModulatableValueModel<float>.Of(0.5f);
        public ModulatableValueModel<float> GlowStrength { get; set; } = ModulatableValueModel<float>.Of(0.5f);
        public ModulatableValueModel<float> GlowFalloff { get; set; } = ModulatableValueModel<float>.Of(0.5f);
        public ModulatableValueModel<float> AmbientGlow { get; set; } = ModulatableValueModel<float>.Of(0.25f);
        public ModulatableValueModel<float> AmbientGlowHeightScale { get; set; } = ModulatableValueModel<float>.Of(0.5f);
        public GenericValueModel<string> ColorA { get; set; } = new("#FF000000");
        public GenericValueModel<string> ColorB { get; set; } = new("#FFFFFFFF");
    }
}
