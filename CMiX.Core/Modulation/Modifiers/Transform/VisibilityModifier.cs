// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Rendering.Lights;

namespace CMiX.Core.Modulation.Modifiers
{
    [ModifierPanel(typeof(LightEntity))]
    [ModifierPanel(typeof(Entity))]
    public class VisibilityModifier : Modifier
    {
        public VisibilityModifier(PartFactory parts) : base(parts)
        {
            Visible = parts.Modulatable<bool>().Labeled(nameof(Visible));
            Modulators.Add(Visible);
        }

        public ModulatableValue<bool> Visible { get; }
    }
}
