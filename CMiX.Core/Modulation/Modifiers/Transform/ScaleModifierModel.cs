// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Modulation.Modifiers;

public record ScaleModifierModel : ModeModifierModel
{
    public ModulatableValueModel<float> X { get; set; } = ModulatableValueModel<float>.Of(1f);
    public ModulatableValueModel<float> Y { get; set; } = ModulatableValueModel<float>.Of(1f);
    public ModulatableValueModel<float> Z { get; set; } = ModulatableValueModel<float>.Of(1f);
    public ModulatableValueModel<float> Uniform { get; set; } = ModulatableValueModel<float>.Of(1f);
}
