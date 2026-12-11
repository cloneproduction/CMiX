// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Rendering.Cameras;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(Camera))]
    public class TargetModifier : Modifier
    {
        public TargetModifier(PartFactory parts) : base(parts)
        {
            X = parts.Modulatable<float>().Labeled(nameof(X));
            Y = parts.Modulatable<float>().Labeled(nameof(Y));
            Z = parts.Modulatable<float>().Labeled(nameof(Z));
            Bindables = new List<ModulatableValue<float>> { X, Y, Z };
        }

        public ModulatableValue<float> X { get; }
        public ModulatableValue<float> Y { get; }
        public ModulatableValue<float> Z { get; }
    }
}
