// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Texturing
{
    public class SamplerState : ControlBase
    {
        public SamplerState(GenericValue<string> borderColor, 
                            GenericValue<TextureAddressMode> addresseU, 
                            GenericValue<TextureAddressMode> addresseV)
        {
            BorderColor = borderColor;
            AddressU = addresseU;
            AddressV = addresseV;
        }

        public GenericValue<string> BorderColor { get; set; }
        public GenericValue<TextureAddressMode> AddressU { get; set; }
        public GenericValue<TextureAddressMode> AddressV { get; set; }
    }
}
