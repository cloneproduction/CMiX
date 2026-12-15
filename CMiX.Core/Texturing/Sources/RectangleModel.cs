// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    // The defaults are the old node Rectangle_Glow on a composition of 16:9.
    public record RectangleModel : TextureSourceShaderModel
    {
        public RectangleModel()
        {
            TextureResolution = new() { Resolution = new(512, 512) };
        }

        public ModulatableVector2Model Center { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableVector2Model Size { get; set; } = ModulatableVector2Model.Of(0.889f, 0.5f);
        public ModulatableValueModel<float> Rotation { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Sides { get; set; } = ModulatableValueModel<float>.Of(4.0f);
        public ModulatableValueModel<float> Roundness { get; set; } = ModulatableValueModel<float>.Of(0.4f);
        public ModulatableValueModel<float> Softness { get; set; } = ModulatableValueModel<float>.Of(0.0625f);
        public ModulatableValueModel<float> Falloff { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Invert { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public GenericValueModel<string> ColorA { get; set; } = new("#FF000000");
        public GenericValueModel<string> ColorB { get; set; } = new("#FFFFFFFF");
    }
}
