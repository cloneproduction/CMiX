// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public class ColorWaveShaper : TextureFilterBase
    {
        public ColorWaveShaper(PartFactory parts) : base(parts)
        {
            Curve = parts.Value<WaveShaperCurve>().Labeled(nameof(Curve));
            Frequency = parts.Make<ModulatableVector4>().Labeled(nameof(Frequency));
            Phase = parts.Make<ModulatableVector4>().Labeled(nameof(Phase));
            Grayscale = parts.Modulatable<float>().Labeled(nameof(Grayscale));
            ShapeAlpha = parts.Modulatable<float>().Labeled(nameof(ShapeAlpha));

            // The order of the shader pins.
            Bindables = new()
            {
                Grayscale, ShapeAlpha,
                Frequency.X, Frequency.Y, Frequency.Z, Frequency.W,
                Phase.X, Phase.Y, Phase.Z, Phase.W
            };
        }

        public GenericValue<WaveShaperCurve> Curve { get; set; }
        public ModulatableVector4 Frequency { get; }
        public ModulatableVector4 Phase { get; }
        public ModulatableValue<float> Grayscale { get; }
        public ModulatableValue<float> ShapeAlpha { get; }
    }
}
