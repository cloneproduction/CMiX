// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Modulation.Modifiers;

public record TexCoordModifierModel : ModulatableModifierModel
{
    public ModulatableVector2Model Location { get; set; } = ModulatableVector2Model.Of(0f, 0f);
    public ModulatableVector2Model Scale { get; set; } = ModulatableVector2Model.Of(1.0f, 1.0f);
    public ModulatableValueModel<float> Rotation { get; set; } = ModulatableValueModel<float>.Of(0f);
    public ModulatableValueModel<float> Uniform { get; set; } = ModulatableValueModel<float>.Of(1.0f);
    public ModifierModeSelectorModel ModifierModeSelector { get; set; } = new(ModifierMode.PerInstance, 1);
}
