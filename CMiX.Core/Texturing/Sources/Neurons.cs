// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    [SourceCategory(SourceCategory.Pattern)]
    public class Neurons : TextureSourceShaderBase
    {
        public Neurons(PartFactory parts) : base(parts)
        {
            Time = parts.Modulatable<float>().Labeled(nameof(Time));
            Scale = parts.Make<ModulatableVector2>().Labeled(nameof(Scale));
            Length = parts.Modulatable<float>().Labeled(nameof(Length));
            Iterations = parts.Modulatable<int>().Labeled(nameof(Iterations));
            Contrast = parts.Modulatable<float>().Labeled(nameof(Contrast));
            Bias = parts.Modulatable<float>().Labeled(nameof(Bias));
            ColorA = parts.Value<string>().Labeled(nameof(ColorA));
            ColorB = parts.Value<string>().Labeled(nameof(ColorB));

            // The order of the shader pins.
            Bindables = new() { Time, Scale.X, Scale.Y, Length, Contrast, Bias };
            BindableIntegers = new() { Iterations };
            Colors = new() { ColorA, ColorB };
        }

        public ModulatableValue<float> Time { get; }
        public ModulatableVector2 Scale { get; }
        public ModulatableValue<float> Length { get; }
        public ModulatableValue<int> Iterations { get; }
        public ModulatableValue<float> Contrast { get; }
        public ModulatableValue<float> Bias { get; }
        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
    }
}
