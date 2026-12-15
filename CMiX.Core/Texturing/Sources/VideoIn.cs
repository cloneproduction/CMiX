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
            Resolution = parts.Make<Integer2>();
            SizeX = Resolution.X;
            SizeY = Resolution.Y;
        }

        // The size that the engine asks the camera for.
        public Integer2 Resolution { get; set; }

        public GenericValue<int> SizeX { get; set; }
        public GenericValue<int> SizeY { get; set; }
    }
}
