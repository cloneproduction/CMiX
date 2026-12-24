// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Modulation.Modifiers;

public record SplitModifierModel : ModifierModel
{
    public GenericValueModel<string> Separator { get; set; } = new(" ");
    public GenericValueModel<SplitType> Type { get; set; } = new(SplitType.Character);
}
