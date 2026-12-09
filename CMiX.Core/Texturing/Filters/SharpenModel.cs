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
    public record SharpenModel : TextureFilterModel
    {
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of("Amount", 0.5f);
        public GenericValueModel<SharpenCombine> Combine { get; set; } = new(SharpenCombine.Add);
        public ModulatableValueModel<int> Levels { get; set; } = ModulatableValueModel<int>.Of("Levels", 7);
        public ModulatableValueModel<float> Shape { get; set; } = ModulatableValueModel<float>.Of("Shape", 0.5f);
        public ModulatableValueModel<float> Radius { get; set; } = ModulatableValueModel<float>.Of("Radius", 0.0f);
        public ModulatableValueModel<float> Clip { get; set; } = ModulatableValueModel<float>.Of("Clip", 0.0f);
    }
}
