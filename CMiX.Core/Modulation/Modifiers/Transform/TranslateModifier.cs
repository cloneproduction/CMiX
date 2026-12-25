// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Rendering.Lights;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation.Modifiers;

[ModifierPanel(typeof(LightEntity))]
[ModifierPanel(typeof(Entity))]
public class TranslateModifier : ModulatableModifier
{
    public TranslateModifier(PartFactory parts) : base(parts)
    {
        Position = parts.Make<ModulatableVector3>().Labeled(nameof(Position));
        Bindables = [Position.X, Position.Y, Position.Z];
    }

    public ModulatableVector3 Position { get; }
}
