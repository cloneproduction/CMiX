// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Sources
{
    [SourceCategory(SourceCategory.Shape)]
    public class GradientMesh : TextureSourceShaderBase
    {
        public GradientMesh(PartFactory parts) : base(parts)
        {
            Time = parts.Modulatable<float>().Labeled(nameof(Time));
            TwistSpeed = parts.Modulatable<float>().Labeled(nameof(TwistSpeed));
            Twist = parts.Modulatable<float>().Labeled(nameof(Twist));
            Wave = parts.Modulatable<float>().Labeled(nameof(Wave));
            Seed = parts.Modulatable<float>().Labeled(nameof(Seed));
            Interpolation = parts.Value<GradientMeshInterpolation>().Labeled(nameof(Interpolation));
            ColorA = parts.Value<string>().Labeled(nameof(ColorA));
            ColorB = parts.Value<string>().Labeled(nameof(ColorB));
            ColorC = parts.Value<string>().Labeled(nameof(ColorC));
            ColorD = parts.Value<string>().Labeled(nameof(ColorD));

            // The order of the shader pins.
            Bindables = new() { Time, TwistSpeed, Twist, Wave, Seed };
            Colors = new() { ColorA, ColorB, ColorC, ColorD };
        }

        public ModulatableValue<float> Time { get; }
        public ModulatableValue<float> TwistSpeed { get; }
        public ModulatableValue<float> Twist { get; }
        public ModulatableValue<float> Wave { get; }
        public ModulatableValue<float> Seed { get; }
        public GenericValue<GradientMeshInterpolation> Interpolation { get; set; }
        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
        public GenericValue<string> ColorC { get; set; }
        public GenericValue<string> ColorD { get; set; }
    }
}
