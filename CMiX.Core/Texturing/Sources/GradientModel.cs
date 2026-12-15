// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Colors;
using CMiX.Core.Modulation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Sources
{
    // The defaults are the old node Gradient: vertical, from black at the top to white at the bottom.
    public record GradientModel : TextureSourceShaderModel
    {
        public GradientModel()
        {
            TextureResolution = new() { Resolution = new(512, 512) };
        }

        public GenericValueModel<GradientKind> Kind { get; set; } = new(GradientKind.Linear);
        public GenericValueModel<Orientation> Orientation { get; set; } = new(Shaders.Orientation.Vertical);
        public ModulatableValueModel<float> Flip { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableVector2Model Center { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableValueModel<float> Radius { get; set; } = ModulatableValueModel<float>.Of(0.5f);
        public ModulatableValueModel<float> Angle { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Gamma { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Cycles { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Phase { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public GenericValueModel<Ramp> Ramp { get; set; } = new(Colors.Ramp.Default());
    }
}
