// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Colors;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Modulation.Modifiers;

public record ColorModifierModel : ModulatableModifierModel
{
    public ModulatableValueModel<float> Hue { get; set; } = ModulatableValueModel<float>.Of(0f);
    public ModulatableValueModel<float> Saturation { get; set; } = ModulatableValueModel<float>.Of(0f);
    public ModulatableValueModel<float> Value { get; set; } = ModulatableValueModel<float>.Of(1f);
    public ModulatableValueModel<float> Alpha { get; set; } = ModulatableValueModel<float>.Of(1f);
    public ModifierModeSelectorModel ModifierModeSelector { get; set; } = new(ModifierMode.PerInstance, 1);
    public GenericValueModel<ColorMode> ColorMode { get; set; } = new(Colors.ColorMode.HSV);
}
