// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public class Invert : TextureFilterBase
    {
        public Invert(PartFactory parts) : base(parts)
        {
            Factor = parts.Modulatable<float>().Labeled(nameof(Factor));
            InvertAlpha = parts.Value<bool>().Labeled(nameof(InvertAlpha));
            InvertChannelSelector = parts.Value<InvertChannel>().Labeled(nameof(InvertChannelSelector));

            // The order of the shader pins.
            Bindables = new() { Factor };
            Switches = new() { InvertAlpha };
        }

        public ModulatableValue<float> Factor { get; }
        public GenericValue<bool> InvertAlpha { get; set; }
        public GenericValue<InvertChannel> InvertChannelSelector { get; set; }
    }
}
