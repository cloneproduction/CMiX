// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Modulation.Modifiers;

public record OrbitModifierModel : ModulatableModifierModel
{
    public ModulatableValueModel<float> Yaw { get; set; } = ModulatableValueModel<float>.Of(0f);
    public ModulatableValueModel<float> Pitch { get; set; } = ModulatableValueModel<float>.Of(0f);
}
