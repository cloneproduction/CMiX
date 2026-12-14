// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    public record ConvolutionModel : TextureFilterModel
    {
        public GenericValueModel<ConvolutionKernel> Kernel { get; set; } = new(ConvolutionKernel.Sharpen);
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Angle { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableVector3Model Row0 { get; set; } = ModulatableVector3Model.Of(0.0f, 1.0f, 0.0f);
        public ModulatableVector3Model Row1 { get; set; } = ModulatableVector3Model.Of(1.0f, -3.0f, 1.0f);
        public ModulatableVector3Model Row2 { get; set; } = ModulatableVector3Model.Of(0.0f, 1.0f, 0.0f);
        public ModulatableValueModel<float> Radius { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Bias { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Mip { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Normalize { get; set; } = ModulatableValueModel<float>.Of(1.0f);
    }
}
