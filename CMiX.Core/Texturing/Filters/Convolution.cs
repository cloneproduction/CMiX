// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Rendering)]
    public partial class Convolution : TextureFilterBase
    {
        public Convolution(PartFactory parts) : base(parts)
        {
            Kernel = parts.Value<ConvolutionKernel>().Labeled(nameof(Kernel));
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
            Angle = parts.Modulatable<float>().Labeled(nameof(Angle));
            Row0 = parts.Make<ModulatableVector3>().Labeled(nameof(Row0));
            Row1 = parts.Make<ModulatableVector3>().Labeled(nameof(Row1));
            Row2 = parts.Make<ModulatableVector3>().Labeled(nameof(Row2));
            Radius = parts.Modulatable<float>().Labeled(nameof(Radius));
            Bias = parts.Modulatable<float>().Labeled(nameof(Bias));
            Mip = parts.Modulatable<float>().Labeled(nameof(Mip));
            Normalize = parts.Modulatable<float>().Labeled(nameof(Normalize));

            // The order of the shader pins.
            Bindables = new()
            {
                Amount, Angle, Radius, Bias, Mip, Normalize,
                Row0.X, Row0.Y, Row0.Z,
                Row1.X, Row1.Y, Row1.Z,
                Row2.X, Row2.Y, Row2.Z
            };
        }

        public GenericValue<ConvolutionKernel> Kernel { get; set; }
        public ModulatableValue<float> Amount { get; }
        public ModulatableValue<float> Angle { get; }
        public ModulatableVector3 Row0 { get; }
        public ModulatableVector3 Row1 { get; }
        public ModulatableVector3 Row2 { get; }
        public ModulatableValue<float> Radius { get; }
        public ModulatableValue<float> Bias { get; }
        public ModulatableValue<float> Mip { get; }
        public ModulatableValue<float> Normalize { get; }

        [ObservableProperty]
        private bool customIsExpanded;
    }
}
