// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    public record MandelbrotModel : TextureSourceShaderModel
    {
        public MandelbrotModel()
        {
            TextureResolution = new() { Resolution = new(512, 512) };
        }

        public ModulatableVector2Model Center { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableValueModel<float> Zoom { get; set; } = ModulatableValueModel<float>.Of(10.0f);
        public ModulatableValueModel<int> Iterations { get; set; } = ModulatableValueModel<int>.Of(16);
        public ModulatableVector2Model Control { get; set; } = ModulatableVector2Model.Of(0.35f, 0.35f);
        public ModulatableValueModel<float> Morph { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Contrast { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Bias { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public GenericValueModel<string> ColorA { get; set; } = new("#FF000000");
        public GenericValueModel<string> ColorB { get; set; } = new("#FFFFFFFF");
    }
}
