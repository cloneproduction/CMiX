// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation.Modifiers;

[ModifierPanel(typeof(Entity))]
public class TexCoordModifier : ModulatableModifier
{
    public TexCoordModifier(PartFactory parts) : base(parts)
    {
        Transform = new TexCoordTransform(parts);
        Bindables = Transform.Bindables;
    }

    public TexCoordTransform Transform { get; }
    public ModulatableVector2 Offset => Transform.Offset;
    public ModulatableVector2 Scale => Transform.Scale;
    public ModulatableValue<float> Rotation => Transform.Rotation;
    public ModulatableValue<float> UniformScale => Transform.UniformScale;
}
