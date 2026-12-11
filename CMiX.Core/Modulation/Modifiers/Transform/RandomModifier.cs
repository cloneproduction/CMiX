// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Factories;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(Entity))]
    public class RandomModifier : Modifier, ISpreadableModifier
    {
        public RandomModifier(PartFactory parts) : base(parts)
        {
            ModifierModeSelector = parts.Make<ModifierModeSelector>();
            Modulators.Add(ModifierModeSelector.Bindables);
            Seed = parts.Modulatable<float>().Labeled(nameof(Seed));
            Center = parts.Modulatable<float>().Labeled(nameof(Center));
            Width = parts.Modulatable<float>().Labeled(nameof(Width));
            Bindables = new List<ModulatableValue<float>> { Seed, Center, Width };
        }

        public ModulatableValue<float> Seed { get; }
        public ModulatableValue<float> Center { get; }
        public ModulatableValue<float> Width { get; }

        public ModifierModeSelector ModifierModeSelector { get; set; }
    }
}
