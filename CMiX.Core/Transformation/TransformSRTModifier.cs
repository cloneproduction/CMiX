// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Modifiers;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation.Modifiers;

namespace CMiX.Core.Transformation
{
    [ModifierPanel(typeof(Entity))]
    public class TransformSRTModifier : Modifier, ISpreadableModifier
    {
        public TransformSRTModifier(PrefabService prefabService,
                            ModulatorHost modulators,
                            ControlRepository controlRepository,
                            ModifierModeSelector modifierModeSelector,
                            ModulatableValue<float> translateX,
                            ModulatableValue<float> translateY,
                            ModulatableValue<float> translateZ,
                            ModulatableValue<float> scaleX,
                            ModulatableValue<float> scaleY,
                            ModulatableValue<float> scaleZ,
                            ModulatableValue<float> scaleUniform,
                            ModulatableValue<float> rotationX,
                            ModulatableValue<float> rotationY,
                            ModulatableValue<float> rotationZ,
                            DirectionXYZ directionXYZ,
                            GenericValue<ModifierMode> mode)
            : base(prefabService, modulators, controlRepository, modifierModeSelector.Bindables)
        {
            ModifierModeSelector = modifierModeSelector;
            DirectionXYZ = directionXYZ;
            Mode = mode;

            Bindables = new List<ModulatableValue<float>>
            {
                translateX, translateY, translateZ,
                scaleX, scaleY, scaleZ, scaleUniform,
                rotationX, rotationY, rotationZ
            };
            TranslateX.Labeled(nameof(TranslateX));
            TranslateY.Labeled(nameof(TranslateY));
            TranslateZ.Labeled(nameof(TranslateZ));
            ScaleX.Labeled(nameof(ScaleX));
            ScaleY.Labeled(nameof(ScaleY));
            ScaleZ.Labeled(nameof(ScaleZ));
            ScaleUniform.Labeled(nameof(ScaleUniform));
            RotationX.Labeled(nameof(RotationX));
            RotationY.Labeled(nameof(RotationY));
            RotationZ.Labeled(nameof(RotationZ));
        }

        public ModifierModeSelector ModifierModeSelector { get; set; }
        public GenericValue<ModifierMode> Mode { get; set; }
        public DirectionXYZ DirectionXYZ { get; set; }

        public ModulatableValue<float> TranslateX => Bindables[0];
        public ModulatableValue<float> TranslateY => Bindables[1];
        public ModulatableValue<float> TranslateZ => Bindables[2];
        public ModulatableValue<float> ScaleX => Bindables[3];
        public ModulatableValue<float> ScaleY => Bindables[4];
        public ModulatableValue<float> ScaleZ => Bindables[5];
        public ModulatableValue<float> ScaleUniform => Bindables[6];
        public ModulatableValue<float> RotationX => Bindables[7];
        public ModulatableValue<float> RotationY => Bindables[8];
        public ModulatableValue<float> RotationZ => Bindables[9];
    }
}
