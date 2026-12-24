// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Modulation.Modifiers;

[ModifierPanel(typeof(TextEntity))]
public class SplitModifier : Modifier
{
    public SplitModifier(PartFactory parts)
    {
        Separator = parts.Value<string>();
        Type = parts.Value<SplitType>();
    }

    public GenericValue<string> Separator { get; set; }
    public GenericValue<SplitType> Type { get; set; }
}
