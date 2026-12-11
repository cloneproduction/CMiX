// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Rendering.Cameras;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(Camera))]
    public class OrbitModifier : Modifier
    {
        public OrbitModifier(PartFactory parts) : base(parts)
        {
            Yaw = parts.Modulatable<float>().Labeled(nameof(Yaw));
            Pitch = parts.Modulatable<float>().Labeled(nameof(Pitch));
            Bindables = new List<ModulatableValue<float>> { Yaw, Pitch };
        }

        public ModulatableValue<float> Yaw { get; }
        public ModulatableValue<float> Pitch { get; }
    }
}
