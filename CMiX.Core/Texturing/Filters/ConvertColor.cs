// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public class ConvertColor : TextureFilterBase
    {
        public ConvertColor(PartFactory parts) : base(parts)
        {
            From = parts.Value<ColorSpace>().Labeled(nameof(From));
            To = parts.Value<ColorSpace>().Labeled(nameof(To));
        }

        public GenericValue<ColorSpace> From { get; set; }
        public GenericValue<ColorSpace> To { get; set; }
    }
}
