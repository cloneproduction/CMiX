// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation.Modifiers;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(Entity))]
    public class LinearModifier : Modifier, ISpreadableModifier
    {
        public LinearModifier(PrefabService prefabService,
                                 ModulatorHost modulators,
                                 ControlRepository controlRepository,
                                 ModifierModeSelector modifierModeSelector,
                                 ModulatableValue<float> width,
                                 ModulatableValue<float> phase)
            : base(prefabService, modulators, controlRepository, modifierModeSelector.Bindables)
        {
            ModifierModeSelector = modifierModeSelector;
            Bindables = new List<ModulatableValue<float>> { width, phase };
            Width.Labeled(nameof(Width));
            Phase.Labeled(nameof(Phase));
        }

        public ModulatableValue<float> Width => Bindables[0];
        public ModulatableValue<float> Phase => Bindables[1];

        public ModifierModeSelector ModifierModeSelector { get; set; }
    }
}
