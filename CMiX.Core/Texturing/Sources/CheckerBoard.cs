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
            ColorA = parts.Value<string>();
            ColorB = parts.Value<string>();
            CellCount = parts.Make<ModulatableVector2>();

            Bindables = new() { CellCount.X, CellCount.Y };
        }

        public ModulatableVector2 CellCount { get; set; }
        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
    }
}
