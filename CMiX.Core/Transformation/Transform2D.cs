// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Transformation
{
    public class Transform2D : ControlBase
    {
        public Transform2D(PartFactory parts)
        {
            UniformScale = parts.Modulatable<float>().Labeled(nameof(UniformScale));
            Translate = parts.Make<ModulatableVector2>().Labeled(nameof(Translate));
            Scale = parts.Make<ModulatableVector2>().Labeled(nameof(Scale));
            Rotate = parts.Modulatable<float>().Labeled(nameof(Rotate));
        }

        public ModulatableValue<float> UniformScale { get; }
        public ModulatableVector2 Translate { get; }
        public ModulatableVector2 Scale { get; }
        public ModulatableValue<float> Rotate { get; }

        // The values that an owner with modulators adds to them.
        public IEnumerable<ModulatableValue<float>> Modulatables =>
            new[] { Translate.X, Translate.Y, Scale.X, Scale.Y, Rotate, UniformScale };
    }
}
