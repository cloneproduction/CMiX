// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;

namespace CMiX.Core.Texturing.Sources
{
    // The shader has no pin of its own: the base gives the Transform and the resolution.
    [SourceCategory(SourceCategory.Shape)]
    public class TexCoord : TextureSourceShaderBase
    {
        public TexCoord(PartFactory parts) : base(parts)
        {
        }
    }
}
