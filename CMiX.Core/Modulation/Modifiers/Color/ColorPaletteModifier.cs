// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Lights;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation.Modifiers;

[ModifierPanel(typeof(LightEntity))]
[ModifierPanel(typeof(Entity))]
public class ColorPaletteModifier : Modifier, IDisposable
{
    public ColorPaletteModifier(PartFactory parts)
    {
        ColorManager = parts.Make<PrefabManager>();
        Resample = parts.Value<ResamplingMethod>();
    }

    public PrefabManager ColorManager { get; set; }
    public GenericValue<ResamplingMethod> Resample { get; set; }

    public void Dispose()
    {
        ColorManager.Dispose();
    }
}
