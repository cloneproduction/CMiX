// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Factories;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(Entity))]
    public class LinearModifier : Modifier, ISpreadableModifier
    {
        public LinearModifier(PartFactory parts) : base(parts)
        {
            ModifierModeSelector = parts.Make<ModifierModeSelector>();
            Modulators.Add(ModifierModeSelector.Bindables);
            Width = parts.Modulatable<float>().Labeled(nameof(Width));
            Phase = parts.Modulatable<float>().Labeled(nameof(Phase));
            Bindables = new List<ModulatableValue<float>> { Width, Phase };
        }

        public ModulatableValue<float> Width { get; }
        public ModulatableValue<float> Phase { get; }

        public ModifierModeSelector ModifierModeSelector { get; set; }
    }
}
