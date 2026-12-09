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
    public record LomographModel : TextureFilterModel
    {
        public GenericValueModel<LomographKind> Kind { get; set; } = new(LomographKind.Shape1);
        public ModulatableValueModel<float> Effect { get; set; } = ModulatableValueModel<float>.Of("Effect", 1.0f);
        public ModulatableValueModel<float> Color { get; set; } = ModulatableValueModel<float>.Of("Color", 0.6f);
        public ModulatableValueModel<float> Contrast { get; set; } = ModulatableValueModel<float>.Of("Contrast", 0.5f);
        public ModulatableValueModel<float> Level { get; set; } = ModulatableValueModel<float>.Of("Level", 0.5f);
        public ModulatableValueModel<float> VignetteStart { get; set; } = ModulatableValueModel<float>.Of("Vignette Start", 0.1f);
        public ModulatableValueModel<float> VignetteAmount { get; set; } = ModulatableValueModel<float>.Of("Vignette Amount", 0.25f);
        public ModulatableValueModel<float> VignetteDodge { get; set; } = ModulatableValueModel<float>.Of("Vignette Dodge", 0.1f);
        public ModulatableValueModel<int> Iterations { get; set; } = ModulatableValueModel<int>.Of("Iterations", 4);
    }
}
