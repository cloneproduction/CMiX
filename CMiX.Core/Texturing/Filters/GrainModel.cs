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
    public record GrainModel : TextureFilterModel
    {
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of("Amount", 0.1f);
        public ModulatableValueModel<float> Size { get; set; } = ModulatableValueModel<float>.Of("Size", 1.0f);
        public ModulatableValueModel<float> Time { get; set; } = ModulatableValueModel<float>.Of("Time", 0.0f);
        public ModulatableValueModel<float> Seed { get; set; } = ModulatableValueModel<float>.Of("Seed", 0.0f);
        public ModulatableValueModel<float> GreyScale { get; set; } = ModulatableValueModel<float>.Of("Grey Scale", 1.0f);
    }
}
