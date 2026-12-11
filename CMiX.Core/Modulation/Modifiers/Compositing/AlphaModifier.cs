// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Factories;

namespace CMiX.Core.Modulation.Modifiers
{
    // Drives the Alpha of a Layer or a Composition on top of its Alpha slider.
    [ModifierPanel(typeof(Layer))]
    [ModifierPanel(typeof(Composition))]
    public class AlphaModifier : Modifier
    {
        public AlphaModifier(PartFactory parts) : base(parts)
        {
            Value = parts.Modulatable<float>().Labeled(nameof(Value));
            Bindables = new List<ModulatableValue<float>> { Value };
        }

        public ModulatableValue<float> Value { get; }
    }
}
