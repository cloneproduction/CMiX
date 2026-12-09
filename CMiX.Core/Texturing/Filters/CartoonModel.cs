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
    public record CartoonModel : TextureFilterModel
    {
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of("Amount", 1.0f);
        public ModulatableValueModel<float> Radius { get; set; } = ModulatableValueModel<float>.Of("Radius", 1.0f);
        public ModulatableValueModel<int> Samples { get; set; } = ModulatableValueModel<int>.Of("Samples", 16);
        public ModulatableValueModel<float> EdgeBoost { get; set; } = ModulatableValueModel<float>.Of("Edge Boost", 0.25f);
        public ModulatableValueModel<float> ColorBoost { get; set; } = ModulatableValueModel<float>.Of("Color Boost", 0.25f);
        public ModulatableValueModel<float> ShadeGamma { get; set; } = ModulatableValueModel<float>.Of("Shade Gamma", 0.5f);
    }
}
