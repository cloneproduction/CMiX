// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Modulation.Modifiers;

public record TranslateModifierModel : ModulatableModifierModel
{
    public ModulatableVector3Model Position { get; set; } = ModulatableVector3Model.Of(0f, 0f, 0f);
}
