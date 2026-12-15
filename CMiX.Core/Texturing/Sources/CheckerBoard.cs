// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Transformation;

namespace CMiX.Core.Texturing.Sources
{
    public class CheckerBoard : TextureSourceBase, ITextureSource
    {
        public CheckerBoard(PartFactory parts) : base(parts)
        {
            TextureResolution = parts.Make<TextureResolution>();
            ColorA = parts.Value<string>();
            ColorB = parts.Value<string>();
            CellCount = parts.Make<ModulatableVector2>();
            Transform2D = parts.Make<Transform2D>();

            Modulators.Add(CellCount.X, CellCount.Y);
        }

        public TextureResolution TextureResolution { get; set; }
        public Transform2D Transform2D { get; set; }
        public ModulatableVector2 CellCount { get; set; }
        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
    }
}
