// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    public record ConvertColorModel : TextureFilterModel
    {
        public GenericValueModel<ColorSpace> From { get; set; } = new(ColorSpace.HSV);
        public GenericValueModel<ColorSpace> To { get; set; } = new(ColorSpace.RGB);
    }
}
