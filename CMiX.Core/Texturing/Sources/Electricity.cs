// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    [SourceCategory(SourceCategory.Pattern)]
    public class Electricity : TextureSourceShaderBase
    {
        public Electricity(PartFactory parts) : base(parts)
        {
            Scale = parts.Modulatable<float>().Labeled(nameof(Scale));
            Time = parts.Modulatable<float>().Labeled(nameof(Time));
            Seed = parts.Modulatable<float>().Labeled(nameof(Seed));
            Height = parts.Modulatable<float>().Labeled(nameof(Height));
            VertexNoise = parts.Modulatable<float>().Labeled(nameof(VertexNoise));
            GlowStrength = parts.Modulatable<float>().Labeled(nameof(GlowStrength));
            GlowFalloff = parts.Modulatable<float>().Labeled(nameof(GlowFalloff));
            AmbientGlow = parts.Modulatable<float>().Labeled(nameof(AmbientGlow));
            AmbientGlowHeightScale = parts.Modulatable<float>().Labeled(nameof(AmbientGlowHeightScale));
            ColorA = parts.Value<string>().Labeled(nameof(ColorA));
            ColorB = parts.Value<string>().Labeled(nameof(ColorB));

            // The order of the shader pins.
            Bindables = new() { Scale, Time, Seed, Height, VertexNoise, GlowStrength, GlowFalloff, AmbientGlow, AmbientGlowHeightScale };
            Colors = new() { ColorA, ColorB };
        }

        public ModulatableValue<float> Scale { get; }
        public ModulatableValue<float> Time { get; }
        public ModulatableValue<float> Seed { get; }
        public ModulatableValue<float> Height { get; }
        public ModulatableValue<float> VertexNoise { get; }
        public ModulatableValue<float> GlowStrength { get; }
        public ModulatableValue<float> GlowFalloff { get; }
        public ModulatableValue<float> AmbientGlow { get; }
        public ModulatableValue<float> AmbientGlowHeightScale { get; }
        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
    }
}
