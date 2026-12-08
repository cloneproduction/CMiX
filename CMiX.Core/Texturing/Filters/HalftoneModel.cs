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
    public record HalftoneModel : TextureFilterModel
    {
        public GenericValueModel<HalftoneMode> Mode { get; set; } = new(HalftoneMode.Pixels);
        public ModulatableValueModel<float> NumberOfTiles { get; set; } = ModulatableValueModel<float>.Of("Tile Count", 48.0f);
        public ModulatableValueModel<float> DotSize { get; set; } = ModulatableValueModel<float>.Of("Dot Size", 0.01f);
        public ModulatableValueModel<float> Softness { get; set; } = ModulatableValueModel<float>.Of("Softness", 1.35f);
        public ModulatableValueModel<float> Brightness { get; set; } = ModulatableValueModel<float>.Of("Brightness", 1.0f);

    }
}
