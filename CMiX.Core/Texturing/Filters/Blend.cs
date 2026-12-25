// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters;

public class Blend : ControlBase
{
    public Blend(PartFactory parts)
    {
        BlendMode = parts.Value<BlendMode>();
        Opacity = parts.Modulatable<float>().Labeled(nameof(Opacity));
    }

    public GenericValue<BlendMode> BlendMode { get; }
    public ModulatableValue<float> Opacity { get; }
}
