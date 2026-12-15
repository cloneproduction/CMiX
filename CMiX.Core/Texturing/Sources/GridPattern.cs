// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Sources
{
    [DisplayName("Grid")]
    [SourceCategory(SourceCategory.Pattern)]
    public class GridPattern : TextureSourceShaderBase
    {
        public GridPattern(PartFactory parts) : base(parts)
        {
            Size = parts.Modulatable<float>().Labeled(nameof(Size));
            Stagger = parts.Modulatable<float>().Labeled(nameof(Stagger));
            RowHeight = parts.Modulatable<float>().Labeled(nameof(RowHeight));
            GridRotation = parts.Modulatable<float>().Labeled(nameof(GridRotation));
            Line = parts.Modulatable<float>().Labeled(nameof(Line));
            Softness = parts.Modulatable<float>().Labeled(nameof(Softness));
            Shape = parts.Value<GridShape>().Labeled(nameof(Shape));
            Dot = parts.Modulatable<float>().Labeled(nameof(Dot));
            Seed = parts.Modulatable<float>().Labeled(nameof(Seed));
            ColorA = parts.Value<string>().Labeled(nameof(ColorA));
            ColorB = parts.Value<string>().Labeled(nameof(ColorB));

            // The order of the shader pins.
            Bindables = new() { Size, Stagger, RowHeight, GridRotation, Line, Softness, Dot, Seed };
            Colors = new() { ColorA, ColorB };
        }

        public ModulatableValue<float> Size { get; }
        public ModulatableValue<float> Stagger { get; }
        public ModulatableValue<float> RowHeight { get; }
        public ModulatableValue<float> GridRotation { get; }
        public ModulatableValue<float> Line { get; }
        public ModulatableValue<float> Softness { get; }
        public GenericValue<GridShape> Shape { get; set; }
        public ModulatableValue<float> Dot { get; }
        public ModulatableValue<float> Seed { get; }
        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
    }
}
