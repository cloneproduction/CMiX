// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Rendering.Lights;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(LightEntity))]
    [ModifierPanel(typeof(Entity))]
    public class CircularSpreadModifier : Modifier, ISpreadableModifier
    {
        public CircularSpreadModifier(PartFactory parts) : base(parts)
        {
            ModifierModeSelector = parts.Make<ModifierModeSelector>();
            Modulators.Add(ModifierModeSelector.Bindables);
            X = parts.Modulatable<float>().Labeled(nameof(X));
            Y = parts.Modulatable<float>().Labeled(nameof(Y));
            Phase = parts.Modulatable<float>().Labeled(nameof(Phase));
            Factor = parts.Modulatable<float>().Labeled(nameof(Factor));
            Bindables = new List<ModulatableValue<float>> { X, Y, Phase, Factor };
        }

        public ModulatableValue<float> X { get; }
        public ModulatableValue<float> Y { get; }
        public ModulatableValue<float> Phase { get; }
        public ModulatableValue<float> Factor { get; }

        public ModifierModeSelector ModifierModeSelector { get; set; }
    }
}
