// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Texturing.Filters;

[FilterCategory(FilterCategory.Color)]
public class Invert : TextureFilterBase
{
    public Invert(PartFactory parts) : base(parts)
    {
        Factor = parts.Modulatable<float>().Labeled(nameof(Factor));
        InvertAlpha = parts.Value<bool>().Labeled(nameof(InvertAlpha));
        InvertChannelSelector = parts.Value<InvertChannel>().Labeled(nameof(InvertChannelSelector));

        // The order of the shader pins.
        Bindables = [Factor];
        Switches = [InvertAlpha];
    }

    public ModulatableValue<float> Factor { get; }
    public GenericValue<bool> InvertAlpha { get; set; }
    public GenericValue<InvertChannel> InvertChannelSelector { get; set; }
}
