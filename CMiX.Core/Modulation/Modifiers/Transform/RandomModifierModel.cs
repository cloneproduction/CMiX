// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Modulation.Modifiers;

public record RandomModifierModel : ModulatableModifierModel
{
    public ModulatableValueModel<float> Seed { get; set; } = ModulatableValueModel<float>.Of(0f);
    public ModulatableValueModel<float> Center { get; set; } = ModulatableValueModel<float>.Of(0f);
    public ModulatableValueModel<float> Width { get; set; } = ModulatableValueModel<float>.Of(1.0f);
    public ModifierModeSelectorModel ModifierModeSelector { get; set; } = new(ModifierMode.PerInstance, 1);
}
