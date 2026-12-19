// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Texturing;

public record SamplerStateModel : IControlModel
{
    public GenericValueModel<string> BorderColor { get; init; } = new("#FFFF00FF");
    public GenericValueModel<TextureAddressMode> AddressU { get; init; } = new(TextureAddressMode.Mirror);
    public GenericValueModel<TextureAddressMode> AddressV { get; init; } = new(TextureAddressMode.Mirror);
}
