// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation.Modifiers;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation;

public abstract class ModeModifier : ModulatableModifier, IModeModifier
{
    protected ModeModifier(PartFactory parts) : base(parts)
    {
        ModifierModeSelector = parts.Make<ModifierModeSelector>();
        Modulators.Add(ModifierModeSelector.Bindables);
    }

    public ModifierModeSelector ModifierModeSelector { get; set; }
}
