// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Colors;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    public record GradientMapModel : TextureFilterModel
    {
        public GenericValueModel<Read> Read { get; set; } = new(Shaders.Read.Luma);
        public ModulatableValueModel<float> Low { get; set; } = ModulatableValueModel<float>.Of("Low", 0.0f);
        public ModulatableValueModel<float> High { get; set; } = ModulatableValueModel<float>.Of("High", 1.0f);
        public ModulatableValueModel<float> Blur { get; set; } = ModulatableValueModel<float>.Of("Blur", 0.0f);
        public GenericValueModel<Ramp> Ramp { get; set; } = new(Colors.Ramp.Default());
        public ModulatableValueModel<float> Cycles { get; set; } = ModulatableValueModel<float>.Of("Cycles", 1.0f);
        public ModulatableValueModel<float> Phase { get; set; } = ModulatableValueModel<float>.Of("Phase", 0.0f);
        public ModulatableValueModel<float> Soften { get; set; } = ModulatableValueModel<float>.Of("Soften", 0.0f);
    }
}
