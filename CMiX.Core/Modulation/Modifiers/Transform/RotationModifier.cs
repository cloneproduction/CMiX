// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Rendering.Lights;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation.Modifiers;

[ModifierPanel(typeof(LightEntity))]
[ModifierPanel(typeof(Entity))]
public class RotationModifier : ModulatableModifier
{
    public RotationModifier(PartFactory parts) : base(parts)
    {
        Rotation = parts.Make<ModulatableVector3>().Labeled(nameof(Rotation));
        Bindables = [Rotation.X, Rotation.Y, Rotation.Z];
    }

    public ModulatableVector3 Rotation { get; }
}
