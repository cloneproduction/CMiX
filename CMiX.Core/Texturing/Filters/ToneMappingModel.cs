// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Foundation.BaseControls;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters;

public record ToneMappingModel : ToneMappingBaseModel
{
    public GenericValueModel<ToneMappingCurve> Curve { get; set; } = new(ToneMappingCurve.Reinhard);
    public ModulatableValueModel<float> WhiteLevel { get; set; } = ModulatableValueModel<float>.Of(1.0f);
    public ModulatableValueModel<float> Saturation { get; set; } = ModulatableValueModel<float>.Of(1.0f);
}
