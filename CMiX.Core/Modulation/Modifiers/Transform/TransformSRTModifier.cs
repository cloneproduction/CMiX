// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(Entity))]
    public class TransformSRTModifier : Modifier, ISpreadableModifier
    {
        public TransformSRTModifier(PartFactory parts) : base(parts)
        {
            ModifierModeSelector = parts.Make<ModifierModeSelector>();
            Modulators.Add(ModifierModeSelector.Bindables);
            DirectionXYZ = parts.Make<DirectionXYZ>();
            Mode = parts.Value<ModifierMode>();

            TranslateX = parts.Modulatable<float>().Labeled(nameof(TranslateX));
            TranslateY = parts.Modulatable<float>().Labeled(nameof(TranslateY));
            TranslateZ = parts.Modulatable<float>().Labeled(nameof(TranslateZ));
            ScaleX = parts.Modulatable<float>().Labeled(nameof(ScaleX));
            ScaleY = parts.Modulatable<float>().Labeled(nameof(ScaleY));
            ScaleZ = parts.Modulatable<float>().Labeled(nameof(ScaleZ));
            ScaleUniform = parts.Modulatable<float>().Labeled(nameof(ScaleUniform));
            RotationX = parts.Modulatable<float>().Labeled(nameof(RotationX));
            RotationY = parts.Modulatable<float>().Labeled(nameof(RotationY));
            RotationZ = parts.Modulatable<float>().Labeled(nameof(RotationZ));
            Bindables = new List<ModulatableValue<float>>
            {
                TranslateX, TranslateY, TranslateZ,
                ScaleX, ScaleY, ScaleZ, ScaleUniform,
                RotationX, RotationY, RotationZ
            };
        }

        public ModifierModeSelector ModifierModeSelector { get; set; }
        public GenericValue<ModifierMode> Mode { get; set; }
        public DirectionXYZ DirectionXYZ { get; set; }

        public ModulatableValue<float> TranslateX { get; }
        public ModulatableValue<float> TranslateY { get; }
        public ModulatableValue<float> TranslateZ { get; }
        public ModulatableValue<float> ScaleX { get; }
        public ModulatableValue<float> ScaleY { get; }
        public ModulatableValue<float> ScaleZ { get; }
        public ModulatableValue<float> ScaleUniform { get; }
        public ModulatableValue<float> RotationX { get; }
        public ModulatableValue<float> RotationY { get; }
        public ModulatableValue<float> RotationZ { get; }
    }
}
