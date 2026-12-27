// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Modulation.Modifiers;

// The model part that the subclasses of ModulatableModifier share. The JSON keys are fixed.
public abstract record ModulatableModifierModel : ModifierModel
{
    public PrefabManagerModel ModulatorManager { get; set; } = new();
}
