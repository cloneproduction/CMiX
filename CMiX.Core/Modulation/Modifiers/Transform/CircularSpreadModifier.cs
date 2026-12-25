// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Rendering.Lights;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation.Modifiers;

[ModifierPanel(typeof(LightEntity))]
[ModifierPanel(typeof(Entity))]
public class CircularSpreadModifier : SpreadModifier
{
    public CircularSpreadModifier(PartFactory parts) : base(parts)
    {
        Width = parts.Make<ModulatableVector2>().Labeled(nameof(Width));
        Phase = parts.Modulatable<float>().Labeled(nameof(Phase));
        Factor = parts.Modulatable<float>().Labeled(nameof(Factor));
        Bindables = [.. Width.Bindables, Phase, Factor];
    }

    public ModulatableVector2 Width { get; }
    public ModulatableValue<float> Phase { get; }
    public ModulatableValue<float> Factor { get; }
}
