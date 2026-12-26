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

        Position = parts.Make<ModulatableVector3>().Labeled(nameof(Position));
        Scale = parts.Make<ModulatableVector3>().Labeled(nameof(Scale));
        UniformScale = parts.Modulatable<float>().Labeled(nameof(UniformScale));
        Rotation = parts.Make<ModulatableVector3>().Labeled(nameof(Rotation));
        Bindables =
        [
            .. Position.Bindables,
            .. Scale.Bindables, UniformScale,
            .. Rotation.Bindables
        ];
    }

    public DirectionXYZ DirectionXYZ { get; set; }

    public ModulatableVector3 Position { get; }
    public ModulatableVector3 Scale { get; }
    public ModulatableValue<float> UniformScale { get; }
    public ModulatableVector3 Rotation { get; }
}
