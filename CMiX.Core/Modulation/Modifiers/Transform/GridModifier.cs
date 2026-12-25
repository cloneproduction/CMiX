// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Rendering.Lights;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation.Modifiers;

[ModifierPanel(typeof(LightEntity))]
[ModifierPanel(typeof(Entity))]
public class GridModifier : ModulatableModifier
{
    public GridModifier(PartFactory parts) : base(parts)
    {
        Count = parts.Make<ModulatableInteger3>().Labeled(nameof(Count));
        Width = parts.Make<ModulatableVector3>().Labeled(nameof(Width));
        Phase = parts.Make<ModulatableVector3>().Labeled(nameof(Phase));
        Modulators.Add(Count.Bindables);
        Bindables = [.. Width.Bindables, .. Phase.Bindables];
    }

    public ModulatableVector3 Width { get; }
    public ModulatableVector3 Phase { get; }
    public ModulatableInteger3 Count { get; }
}
