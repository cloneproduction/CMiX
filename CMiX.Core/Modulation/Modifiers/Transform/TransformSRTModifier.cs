// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Modulation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation.Modifiers;

[ModifierPanel(typeof(Entity))]
public class TransformSRTModifier : ModulatableModifier
{
    public TransformSRTModifier(PartFactory parts) : base(parts)
    {
        DirectionXYZ = parts.Make<DirectionXYZ>();

        Translate = parts.Make<ModulatableVector3>().Labeled(nameof(Translate));
        Scale = parts.Make<ModulatableVector3>().Labeled(nameof(Scale));
        ScaleUniform = parts.Modulatable<float>().Labeled(nameof(ScaleUniform));
        Rotation = parts.Make<ModulatableVector3>().Labeled(nameof(Rotation));
        Bindables =
        [
            Translate.X, Translate.Y, Translate.Z,
            Scale.X, Scale.Y, Scale.Z, ScaleUniform,
            Rotation.X, Rotation.Y, Rotation.Z
        ];
    }

    public DirectionXYZ DirectionXYZ { get; set; }

    public ModulatableVector3 Translate { get; }
    public ModulatableVector3 Scale { get; }
    public ModulatableValue<float> ScaleUniform { get; }
    public ModulatableVector3 Rotation { get; }
}
