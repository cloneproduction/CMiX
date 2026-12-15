// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    public record GradientModel : TextureSourceShaderModel
    {
        public GradientModel()
        {
            TextureResolution = new() { Resolution = new(512, 512) };
        }

        public ModulatableValueModel<float> Gamma { get; set; } = ModulatableValueModel<float>.Of(2.2f);
        public GenericValueModel<string> From { get; set; } = new("#FFFFFFFF");
        public GenericValueModel<string> To { get; set; } = new("#FF000000");
        public GenericValueModel<bool> Horizontal { get; set; } = new(false);
    }
}
