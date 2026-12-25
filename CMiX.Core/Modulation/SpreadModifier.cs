// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation.Modifiers;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation;

public abstract class SpreadModifier : ModulatableModifier, IModeModifier
{
    protected SpreadModifier(PartFactory parts) : base(parts)
    {
        ModifierModeSelector = parts.Make<ModifierModeSelector>();
        Count = parts.Modulatable<int>().Labeled(nameof(Count));
        Modulators.Add(Count);
    }

    public ModifierModeSelector ModifierModeSelector { get; set; }
    public ModulatableValue<int> Count { get; }
}
