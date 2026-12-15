// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Sources
{
    public record GradientMeshModel : TextureSourceShaderModel
    {
        public GradientMeshModel()
        {
            TextureResolution = new() { Resolution = new(512, 512) };
        }

        public ModulatableValueModel<float> Time { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> TwistSpeed { get; set; } = ModulatableValueModel<float>.Of(0.1f);
        public ModulatableValueModel<float> Twist { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Wave { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Seed { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public GenericValueModel<GradientMeshInterpolation> Interpolation { get; set; } = new(GradientMeshInterpolation.Perceptual);
        public GenericValueModel<string> ColorA { get; set; } = new("#FF3162EE");
        public GenericValueModel<string> ColorB { get; set; } = new("#FFF4CD9F");
        public GenericValueModel<string> ColorC { get; set; } = new("#FF59B5F3");
        public GenericValueModel<string> ColorD { get; set; } = new("#FFE882CC");
    }
}
