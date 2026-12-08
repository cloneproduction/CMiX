// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    public record TransformColorChannelModel : TextureFilterModel
    {
        public GenericValueModel<ColorSpace> Space { get; set; } = new(ColorSpace.RGB);
        public Transform2DModel Transform0 { get; set; } = new();
        public Transform2DModel Transform1 { get; set; } = new();
        public Transform2DModel Transform2 { get; set; } = new();
        public Transform2DModel Transform3 { get; set; } = new();
    }
}
