// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    public record WhiteNoiseModel : TextureSourceShaderModel
    {
        public WhiteNoiseModel()
        {
            TextureResolution = new() { Resolution = new(512, 512) };
        }

        public ModulatableValueModel<float> Size { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Time { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Seed { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Morph { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Contrast { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Bias { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public GenericValueModel<string> ColorA { get; set; } = new("#FF000000");
        public GenericValueModel<string> ColorB { get; set; } = new("#FFFFFFFF");
    }
}
