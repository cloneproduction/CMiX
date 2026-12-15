// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Sources
{
    [SourceCategory(SourceCategory.Pattern)]
    public class CheckerBoard : TextureSourceShaderBase
    {
        public CheckerBoard(PartFactory parts) : base(parts)
        {
            Size = parts.Modulatable<float>().Labeled(nameof(Size));
            RowHeight = parts.Modulatable<float>().Labeled(nameof(RowHeight));
            Softness = parts.Modulatable<float>().Labeled(nameof(Softness));
            ColorA = parts.Value<string>().Labeled(nameof(ColorA));
            ColorB = parts.Value<string>().Labeled(nameof(ColorB));

            // The order of the shader pins.
            Bindables = new() { Size, RowHeight, Softness };
            Colors = new() { ColorA, ColorB };
        }

        public ModulatableValue<float> Size { get; }
        public ModulatableValue<float> RowHeight { get; }
        public ModulatableValue<float> Softness { get; }
        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
    }
}
