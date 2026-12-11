// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Distortion)]
    public class UndistortOpenCV : TextureFilterBase
    {
        public UndistortOpenCV(PartFactory parts) : base(parts)
        {
            FocalLength = parts.Make<ModulatableVector2>().Labeled(nameof(FocalLength));
            OpticalCenter = parts.Make<ModulatableVector2>().Labeled(nameof(OpticalCenter));
            RadialCoefficients = parts.Make<ModulatableVector3>().Labeled(nameof(RadialCoefficients));
            TangentialCoefficients = parts.Make<ModulatableVector2>().Labeled(nameof(TangentialCoefficients));
            PixelCenter = parts.Value<PixelCenter>().Labeled(nameof(PixelCenter));

            // The order of the shader pins.
            Bindables = new()
            {
                FocalLength.X, FocalLength.Y,
                OpticalCenter.X, OpticalCenter.Y,
                RadialCoefficients.X, RadialCoefficients.Y, RadialCoefficients.Z,
                TangentialCoefficients.X, TangentialCoefficients.Y
            };
        }

        public ModulatableVector2 FocalLength { get; }
        public ModulatableVector2 OpticalCenter { get; }
        public ModulatableVector3 RadialCoefficients { get; }
        public ModulatableVector2 TangentialCoefficients { get; }
        public GenericValue<PixelCenter> PixelCenter { get; set; }
    }
}
