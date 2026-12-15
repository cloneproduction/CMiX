// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Texturing.Sources
{
    public class VideoIn : TextureSourceBase, ITextureSource
    {
        public VideoIn(PartFactory parts) : base(parts)
        {
            SizeX = parts.Value<int>();
            SizeY = parts.Value<int>();
        }

        public GenericValue<int> SizeX { get; set; }
        public GenericValue<int> SizeY { get; set; }
    }
}
