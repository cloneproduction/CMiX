// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Modulation.Modifiers;

public record TransformSRTModifierModel : ModulatableModifierModel
{
    public ModulatableVector3Model Translate { get; set; } = ModulatableVector3Model.Of(0f, 0f, 0f);
    public ModulatableVector3Model Scale { get; set; } = ModulatableVector3Model.Of(1f, 1f, 1f);
    public ModulatableValueModel<float> ScaleUniform { get; set; } = ModulatableValueModel<float>.Of(1f);
    public ModulatableVector3Model Rotation { get; set; } = ModulatableVector3Model.Of(0f, 0f, 0f);
    public DirectionXYZModel DirectionXYZ { get; set; } = new(false, false, false);
}
