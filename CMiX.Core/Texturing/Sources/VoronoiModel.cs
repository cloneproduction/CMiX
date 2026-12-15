// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Sources
{
    public record VoronoiModel : TextureSourceShaderModel
    {
        public VoronoiModel()
        {
            TextureResolution = new() { Resolution = new(512, 512) };
        }

        public ModulatableValueModel<float> Scale { get; set; } = ModulatableValueModel<float>.Of(8.0f);
        public ModulatableVector2Model Offset { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableValueModel<float> Time { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Seed { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Jitter { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public GenericValueModel<VoronoiMetric> Metric { get; set; } = new(VoronoiMetric.Euclid);
        public GenericValueModel<VoronoiOutput> Output { get; set; } = new(VoronoiOutput.Border);
        public ModulatableValueModel<float> Inside { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> InsideFade { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Contrast { get; set; } = ModulatableValueModel<float>.Of(100.0f);
        public ModulatableValueModel<float> Bias { get; set; } = ModulatableValueModel<float>.Of(49.5f);
        public GenericValueModel<string> ColorA { get; set; } = new("#FFFFFFFF");
        public GenericValueModel<string> ColorB { get; set; } = new("#00000000");
    }
}
