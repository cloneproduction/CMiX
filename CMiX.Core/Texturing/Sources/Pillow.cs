// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    [SourceCategory(SourceCategory.Shape)]
    public class Pillow : TextureSourceShaderBase
    {
        public Pillow(PartFactory parts) : base(parts)
        {
            Size = parts.Make<ModulatableVector2>().Labeled(nameof(Size));
            Falloff = parts.Make<ModulatableVector2>().Labeled(nameof(Falloff));
            ColorA = parts.Value<string>().Labeled(nameof(ColorA));
            ColorB = parts.Value<string>().Labeled(nameof(ColorB));

            // The order of the shader pins.
            Bindables = new() { Size.X, Size.Y, Falloff.X, Falloff.Y };
            Colors = new() { ColorA, ColorB };
        }

        public ModulatableVector2 Size { get; }
        public ModulatableVector2 Falloff { get; }
        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
    }
}
