// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    [SourceCategory(SourceCategory.Noise)]
    public class Liquish : TextureSourceShaderBase
    {
        public Liquish(PartFactory parts) : base(parts)
        {
            Time = parts.Modulatable<float>().Labeled(nameof(Time));
            Seed = parts.Modulatable<float>().Labeled(nameof(Seed));
            Shade = parts.Modulatable<float>().Labeled(nameof(Shade));
            ColorA = parts.Value<string>().Labeled(nameof(ColorA));
            ColorB = parts.Value<string>().Labeled(nameof(ColorB));
            ColorC = parts.Value<string>().Labeled(nameof(ColorC));

            // The order of the shader pins.
            Bindables = new() { Time, Seed, Shade };
            Colors = new() { ColorA, ColorB, ColorC };
        }

        public ModulatableValue<float> Time { get; }
        public ModulatableValue<float> Seed { get; }
        public ModulatableValue<float> Shade { get; }
        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
        public GenericValue<string> ColorC { get; set; }
    }
}
