// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    public record QuasiCrystalModel : TextureSourceShaderModel
    {
        public QuasiCrystalModel()
        {
            TextureResolution = new() { Resolution = new(512, 512) };
        }

        public ModulatableValueModel<float> Scale { get; set; } = ModulatableValueModel<float>.Of(56.0f);
        public ModulatableVector2Model Offset { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableValueModel<float> Time { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<int> Waves { get; set; } = ModulatableValueModel<int>.Of(5);
        public ModulatableValueModel<float> Contrast { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Bias { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public GenericValueModel<string> ColorA { get; set; } = new("#FFFFFFFF");
        public GenericValueModel<string> ColorB { get; set; } = new("#FF000000");
    }
}
