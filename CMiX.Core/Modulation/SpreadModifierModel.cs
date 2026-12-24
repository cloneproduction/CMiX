// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Modulation;

// The model part that the subclasses of SpreadModifier share. The JSON keys are fixed.
public abstract record SpreadModifierModel : ModeModifierModel
{
    public ModulatableValueModel<int> Count { get; set; } = ModulatableValueModel<int>.Of(1);
}
