// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Modulation.Modifiers;

public record ScaleModifierModel : ModulatableModifierModel
{
    public ModulatableVector3Model Scale { get; set; } = ModulatableVector3Model.Of(1f, 1f, 1f);
    public ModulatableValueModel<float> UniformScale{ get; set; } = ModulatableValueModel<float>.Of(1f);
}
