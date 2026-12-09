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
    public record EdgeModel : TextureFilterModel
    {
        public GenericValueModel<EdgeMethod> Method { get; set; } = new(EdgeMethod.Sobel);
        public ModulatableValueModel<float> Radius { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Mip { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Gain { get; set; } = ModulatableValueModel<float>.Of(4.0f);
        public ModulatableValueModel<float> Threshold { get; set; } = ModulatableValueModel<float>.Of(0.5f);
        public ModulatableValueModel<float> Softness { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Invert { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public GenericValueModel<Ramp> Ramp { get; set; } = new(Colors.Ramp.Default());
        public ModulatableValueModel<float> Cycles { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Phase { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Desaturate { get; set; } = ModulatableValueModel<float>.Of(0.0f);
    }
}
