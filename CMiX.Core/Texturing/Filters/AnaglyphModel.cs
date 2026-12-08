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
    public record AnaglyphModel : TextureFilterModel
    {
        public ModulatableValueModel<float> Shift { get; set; } = ModulatableValueModel<float>.Of("Shift", 0.00694f);
        public ModulatableValueModel<float> Neutral { get; set; } = ModulatableValueModel<float>.Of("Neutral", 0.1f);
        public GenericValueModel<Read> DepthRead { get; set; } = new(Read.Red);
        public ModulatableValueModel<float> Mip { get; set; } = ModulatableValueModel<float>.Of("Mip", 2.09f);
    }
}
