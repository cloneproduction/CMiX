// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Texturing
{
    public class Texture : ControlBase
    {
        public Texture(PartFactory parts)
        {
            DiffuseTexture = parts.Make<DiffuseTexture>();
            MaskTexture = parts.Make<MaskTexture>();
        }

        public DiffuseTexture DiffuseTexture { get; set; }
        public MaskTexture MaskTexture { get; set; }
    }
}
