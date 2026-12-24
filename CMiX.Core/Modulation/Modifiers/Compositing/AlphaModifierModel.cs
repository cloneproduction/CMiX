// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Modulation.Modifiers;

public record AlphaModifierModel : ModulatableModifierModel
{
    public ModulatableValueModel<float> Value { get; set; } = ModulatableValueModel<float>.Of(1.0f);
}
