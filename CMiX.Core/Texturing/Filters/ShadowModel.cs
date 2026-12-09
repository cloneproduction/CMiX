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
    public record ShadowModel : TextureFilterModel
    {
        public ModulatableValueModel<float> Opacity { get; set; } = ModulatableValueModel<float>.Of("Opacity", 1.0f);
        public GenericValueModel<string> Color { get; set; } = new("#FF000000");
        public ModulatableValueModel<float> Offset { get; set; } = ModulatableValueModel<float>.Of("Offset", 0.0705f);
        public ModulatableValueModel<float> Angle { get; set; } = ModulatableValueModel<float>.Of("Angle", 0.85f);
        public ModulatableValueModel<float> Radius { get; set; } = ModulatableValueModel<float>.Of("Radius", 57.0f);
        public ModulatableValueModel<int> Samples { get; set; } = ModulatableValueModel<int>.Of("Samples", 32);
        public ModulatableValueModel<float> Mip { get; set; } = ModulatableValueModel<float>.Of("Mip", 5.45f);
        public ModulatableValueModel<float> Extension { get; set; } = ModulatableValueModel<float>.Of("Extension", 0.0f);
    }
}
