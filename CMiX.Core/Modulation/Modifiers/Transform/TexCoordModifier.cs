// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation.Modifiers;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(Entity))]
    public class TexCoordModifier : Modifier, ISpreadableModifier
    {
        public TexCoordModifier(PrefabService prefabService,
                                ModulatorHost modulators,
                                ControlRepository controlRepository,
                                ModifierModeSelector modifierModeSelector,
                                ModulatableValue<float> locationX, 
                                ModulatableValue<float> locationY,
                                ModulatableValue<float> scaleX, 
                                ModulatableValue<float> scaleY,
                                ModulatableValue<float> rotation,
                                ModulatableValue<float> uniform)
            : base(prefabService, modulators, controlRepository, modifierModeSelector.Bindables)
        {
            ModifierModeSelector = modifierModeSelector;
            Transform = new TexCoordTransform(locationX, locationY, scaleX, scaleY, rotation, uniform);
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
