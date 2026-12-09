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
    public record NormalMapModel : TextureFilterModel
    {
        public GenericValueModel<Read> Read { get; set; } = new(Shaders.Read.Luma);
        public ModulatableValueModel<float> Strength { get; set; } = ModulatableValueModel<float>.Of("Strength", 2.0f);
        public ModulatableValueModel<float> Radius { get; set; } = ModulatableValueModel<float>.Of("Radius", 1.0f);
        public ModulatableValueModel<float> Shape { get; set; } = ModulatableValueModel<float>.Of("Shape", 0.0f);
        public ModulatableValueModel<float> FlipY { get; set; } = ModulatableValueModel<float>.Of("Flip Y", 1.0f);
        public ModulatableValueModel<float> Mip { get; set; } = ModulatableValueModel<float>.Of("Mip", 0.0f);
        public ModulatableValueModel<int> Levels { get; set; } = ModulatableValueModel<int>.Of("Levels", 3);
    }
}
