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
    public record KuwaharaModel : TextureFilterModel
    {
        public ModulatableValueModel<float> Radius { get; set; } = ModulatableValueModel<float>.Of("Radius", 4.0f);
        public ModulatableValueModel<int> Sectors { get; set; } = ModulatableValueModel<int>.Of("Sectors", 8);
        public GenericValueModel<KuwaharaWeight> Weight { get; set; } = new(KuwaharaWeight.Gaussian);
        public ModulatableValueModel<float> Sharpness { get; set; } = ModulatableValueModel<float>.Of("Sharpness", 8.0f);
        public ModulatableValueModel<int> Samples { get; set; } = ModulatableValueModel<int>.Of("Samples", 16);
        public ModulatableValueModel<float> Mip { get; set; } = ModulatableValueModel<float>.Of("Mip", 0.0f);
    }
}
