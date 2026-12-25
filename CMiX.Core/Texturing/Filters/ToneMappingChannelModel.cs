// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Foundation.BaseControls;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters;

public record ToneMappingChannelModel : ToneMappingBaseModel
{
    public GenericValueModel<ToneMappingChannelCurve> Curve { get; set; } = new(ToneMappingChannelCurve.Linear);
}
