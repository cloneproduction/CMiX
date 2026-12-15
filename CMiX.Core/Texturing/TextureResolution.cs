// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Texturing
{
    public class TextureResolution : ControlBase
    {
        public TextureResolution(PartFactory parts)
        {
            Resolution = parts.Make<Integer2>();
            UseCompositionResolution = parts.Value<bool>();
        }

        public Integer2 Resolution { get; set; }
        public GenericValue<bool> UseCompositionResolution { get; set; }
    }
}
