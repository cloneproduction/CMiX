// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    public record HeightShadowsModel : TextureFilterModel
    {
        public GenericValueModel<Read> Read { get; set; } = new(Shaders.Read.Luma);
        public ModulatableValueModel<float> Height { get; set; } = ModulatableValueModel<float>.Of(0.5f);
        public ModulatableVector3Model Direction { get; set; } = ModulatableVector3Model.Of(0.5f, 0.5f, 0.5f);
        public ModulatableValueModel<float> DotTolerance { get; set; } = ModulatableValueModel<float>.Of(0.5f);
        public ModulatableValueModel<float> RayJitter { get; set; } = ModulatableValueModel<float>.Of(0.1f);
        public ModulatableValueModel<float> RayLength { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Fade { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Falloff { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Blur { get; set; } = ModulatableValueModel<float>.Of(0.01f);
        public ModulatableValueModel<float> BlurPower { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Sharpness { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Opacity { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public GenericValueModel<string> Color { get; set; } = new("#FF000000");
    }
}
