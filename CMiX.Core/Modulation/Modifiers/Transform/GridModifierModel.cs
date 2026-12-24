// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Modulation.Modifiers;

public record GridModifierModel : ModulatableModifierModel
{
    public ModulatableVector3Model Width { get; set; } = ModulatableVector3Model.Of(0f, 0f, 0f);
    public ModulatableVector3Model Phase { get; set; } = ModulatableVector3Model.Of(0f, 0f, 0f);
    public ModulatableValueModel<int> CountX { get; set; } = ModulatableValueModel<int>.Of(1);
    public ModulatableValueModel<int> CountY { get; set; } = ModulatableValueModel<int>.Of(1);
    public ModulatableValueModel<int> CountZ { get; set; } = ModulatableValueModel<int>.Of(1);
}
