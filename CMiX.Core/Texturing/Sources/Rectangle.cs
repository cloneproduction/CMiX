// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    [SourceCategory(SourceCategory.Shape)]
    public class Rectangle : TextureSourceShaderBase
    {
        public Rectangle(PartFactory parts) : base(parts)
        {
            Center = parts.Make<ModulatableVector2>().Labeled(nameof(Center));
            Size = parts.Make<ModulatableVector2>().Labeled(nameof(Size));
            Rotation = parts.Modulatable<float>().Labeled(nameof(Rotation));
            Sides = parts.Modulatable<float>().Labeled(nameof(Sides));
            Roundness = parts.Modulatable<float>().Labeled(nameof(Roundness));
            Softness = parts.Modulatable<float>().Labeled(nameof(Softness));
            Falloff = parts.Modulatable<float>().Labeled(nameof(Falloff));
            Invert = parts.Modulatable<float>().Labeled(nameof(Invert));
            ColorA = parts.Value<string>().Labeled(nameof(ColorA));
            ColorB = parts.Value<string>().Labeled(nameof(ColorB));

            // The order of the shader pins.
            Bindables = new() { Center.X, Center.Y, Size.X, Size.Y, Rotation, Sides, Roundness, Softness, Falloff, Invert };
            Colors = new() { ColorA, ColorB };
        }

        public ModulatableVector2 Center { get; }
        public ModulatableVector2 Size { get; }
        public ModulatableValue<float> Rotation { get; }
        public ModulatableValue<float> Sides { get; }
        public ModulatableValue<float> Roundness { get; }
        public ModulatableValue<float> Softness { get; }
        public ModulatableValue<float> Falloff { get; }
        public ModulatableValue<float> Invert { get; }
        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
    }
}
