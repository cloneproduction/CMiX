// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Sources
{
    [SourceCategory(SourceCategory.Noise)]
    public class Noise : TextureSourceShaderBase
    {
        public Noise(PartFactory parts) : base(parts)
        {
            Scale = parts.Modulatable<float>().Labeled(nameof(Scale));
            Offset = parts.Make<ModulatableVector2>().Labeled(nameof(Offset));
            Time = parts.Modulatable<float>().Labeled(nameof(Time));
            Seed = parts.Modulatable<float>().Labeled(nameof(Seed));
            Kind = parts.Value<NoiseKind>().Labeled(nameof(Kind));
            Contrast = parts.Modulatable<float>().Labeled(nameof(Contrast));
            Bias = parts.Modulatable<float>().Labeled(nameof(Bias));
            ColorA = parts.Value<string>().Labeled(nameof(ColorA));
            ColorB = parts.Value<string>().Labeled(nameof(ColorB));

            // The order of the shader pins.
            Bindables = new() { Scale, Offset.X, Offset.Y, Time, Seed, Contrast, Bias };
            Colors = new() { ColorA, ColorB };
        }

        public ModulatableValue<float> Scale { get; }
        public ModulatableVector2 Offset { get; }
        public ModulatableValue<float> Time { get; }
        public ModulatableValue<float> Seed { get; }
        public GenericValue<NoiseKind> Kind { get; set; }
        public ModulatableValue<float> Contrast { get; }
        public ModulatableValue<float> Bias { get; }
        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
    }
}
