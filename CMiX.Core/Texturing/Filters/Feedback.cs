// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Texturing.Filters;

[FilterCategory(FilterCategory.Blend)]
public class Feedback : TextureFilterBase
{
    public Feedback(PartFactory parts) : base(parts)
    {
        Factor = parts.Modulatable<float>().Labeled(nameof(Factor));

        // The order of the shader pins.
        Bindables = [Factor];
    }

    public ModulatableValue<float> Factor { get; }
}
