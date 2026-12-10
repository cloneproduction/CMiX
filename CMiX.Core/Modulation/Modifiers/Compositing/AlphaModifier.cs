// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Modifiers;
using CMiX.Core.Prefabs;

namespace CMiX.Core.Modulation.Modifiers
{
    // Drives the Alpha of a Layer or a Composition on top of its Alpha slider.
    [ModifierPanel(typeof(Layer))]
    [ModifierPanel(typeof(Composition))]
    public class AlphaModifier : Modifier
    {
        public AlphaModifier(ModulatorHost modulators,
                             ControlRepository controlRepository,
                             ModulatableValue<float> bindableValue)
            : base(modulators, controlRepository, Array.Empty<IModulatorBindable>())
        {
            Bindables = new List<ModulatableValue<float>> { bindableValue };
            Value.Labeled(nameof(Value));
        }

        public ModulatableValue<float> Value => Bindables[0];
    }
}
