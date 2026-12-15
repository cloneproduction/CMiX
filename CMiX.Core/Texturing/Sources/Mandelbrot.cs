// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    [SourceCategory(SourceCategory.Pattern)]
    public class Mandelbrot : TextureSourceShaderBase
    {
        public Mandelbrot(PartFactory parts) : base(parts)
        {
            Center = parts.Make<ModulatableVector2>().Labeled(nameof(Center));
            Zoom = parts.Modulatable<float>().Labeled(nameof(Zoom));
            Iterations = parts.Modulatable<int>().Labeled(nameof(Iterations));
            Control = parts.Make<ModulatableVector2>().Labeled(nameof(Control));
            Morph = parts.Modulatable<float>().Labeled(nameof(Morph));
            Contrast = parts.Modulatable<float>().Labeled(nameof(Contrast));
            Bias = parts.Modulatable<float>().Labeled(nameof(Bias));
            ColorA = parts.Value<string>().Labeled(nameof(ColorA));
            ColorB = parts.Value<string>().Labeled(nameof(ColorB));

            // The order of the shader pins.
            Bindables = new() { Center.X, Center.Y, Zoom, Control.X, Control.Y, Morph, Contrast, Bias };
            BindableIntegers = new() { Iterations };
            Colors = new() { ColorA, ColorB };
        }

        public ModulatableVector2 Center { get; }
        public ModulatableValue<float> Zoom { get; }
        public ModulatableValue<int> Iterations { get; }
        public ModulatableVector2 Control { get; }
        public ModulatableValue<float> Morph { get; }
        public ModulatableValue<float> Contrast { get; }
        public ModulatableValue<float> Bias { get; }
        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
    }
}
