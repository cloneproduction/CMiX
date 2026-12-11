// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Texturing
{
    public class SamplerState : ControlBase
    {
        public SamplerState(PartFactory parts)
        {
            BorderColor = parts.Value<string>();
            AddressU = parts.Value<TextureAddressMode>();
            AddressV = parts.Value<TextureAddressMode>();
        }

        public GenericValue<string> BorderColor { get; set; }
        public GenericValue<TextureAddressMode> AddressU { get; set; }
        public GenericValue<TextureAddressMode> AddressV { get; set; }
    }
}
