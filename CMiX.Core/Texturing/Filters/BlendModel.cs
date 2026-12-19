// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters;

public record BlendModel : IControlModel
{
    public GenericValueModel<BlendMode> BlendMode { get; set; } = new(Shaders.BlendMode.Normal);
    public ModulatableValueModel<float> Opacity { get; set; } = ModulatableValueModel<float>.Of(1.0f);

    public static BlendModel Of(BlendMode mode) => new() { BlendMode = new(mode) };
}
