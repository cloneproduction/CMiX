// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    [SourceCategory(SourceCategory.Noise)]
    public class Voronoise : TextureSourceShaderBase
    {
        public Voronoise(PartFactory parts) : base(parts)
        {
            Time = parts.Modulatable<float>().Labeled(nameof(Time));
            Seed = parts.Modulatable<float>().Labeled(nameof(Seed));
            Jitter = parts.Modulatable<float>().Labeled(nameof(Jitter));
            Blur = parts.Modulatable<float>().Labeled(nameof(Blur));
            Contrast = parts.Modulatable<float>().Labeled(nameof(Contrast));
            Bias = parts.Modulatable<float>().Labeled(nameof(Bias));
            ColorA = parts.Value<string>().Labeled(nameof(ColorA));
            ColorB = parts.Value<string>().Labeled(nameof(ColorB));

            // The order of the shader pins.
            Bindables = new() { Time, Seed, Jitter, Blur, Contrast, Bias };
            Colors = new() { ColorA, ColorB };
        }

        public ModulatableValue<float> Time { get; }
        public ModulatableValue<float> Seed { get; }
        public ModulatableValue<float> Jitter { get; }
        public ModulatableValue<float> Blur { get; }
        public ModulatableValue<float> Contrast { get; }
        public ModulatableValue<float> Bias { get; }
        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
    }
}
