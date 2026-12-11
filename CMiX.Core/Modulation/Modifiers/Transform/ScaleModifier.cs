// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Factories;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(Entity))]
    public class ScaleModifier : Modifier, ISpreadableModifier
    {
        public ScaleModifier(PartFactory parts) : base(parts)
        {
            ModifierModeSelector = parts.Make<ModifierModeSelector>();
            Modulators.Add(ModifierModeSelector.Bindables);
            X = parts.Modulatable<float>().Labeled(nameof(X));
            Y = parts.Modulatable<float>().Labeled(nameof(Y));
            Z = parts.Modulatable<float>().Labeled(nameof(Z));
            Uniform = parts.Modulatable<float>().Labeled(nameof(Uniform));
            Bindables = new List<ModulatableValue<float>> { X, Y, Z, Uniform };
        }

        public ModulatableValue<float> X { get; }
        public ModulatableValue<float> Y { get; }
        public ModulatableValue<float> Z { get; }

        public ModulatableValue<float> Uniform { get; }

        public ModifierModeSelector ModifierModeSelector { get; set; }
    }
}
