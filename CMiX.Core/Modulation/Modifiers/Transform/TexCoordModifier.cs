// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Factories;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(Entity))]
    public class TexCoordModifier : Modifier, ISpreadableModifier
    {
        public TexCoordModifier(PartFactory parts, ModulatorHost modulators, ModifierModeSelector modifierModeSelector)
            : base(modulators, modifierModeSelector.Bindables)
        {
            ModifierModeSelector = modifierModeSelector;
            Transform = new TexCoordTransform(parts);
            Bindables = Transform.Bindables;
        }

        public TexCoordTransform Transform { get; }
        public ModulatableVector2 Location => Transform.Location;
        public ModulatableVector2 Scale => Transform.Scale;
        public ModulatableValue<float> Rotation => Transform.Rotation;
        public ModulatableValue<float> Uniform => Transform.Uniform;

        public ModifierModeSelector ModifierModeSelector { get; set; }
    }
}
