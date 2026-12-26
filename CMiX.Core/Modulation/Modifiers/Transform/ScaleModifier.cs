// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation.Modifiers;

[ModifierPanel(typeof(Entity))]
public class ScaleModifier : ModulatableModifier
{
    public ScaleModifier(PartFactory parts) : base(parts)
    {
        Scale = parts.Make<ModulatableVector3>().Labeled(nameof(Scale));
        UniformScale = parts.Modulatable<float>().Labeled(nameof(UniformScale));
        Bindables = [.. Scale.Bindables, UniformScale];
    }

    public ModulatableVector3 Scale { get; }
    public ModulatableValue<float> UniformScale { get; }
}
