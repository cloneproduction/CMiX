// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;
using CMiX.Shaders;
using static CMiX.Core.Modulation.ModulatableValueModel<float>;

namespace CMiX.Core.Texturing.Sources
{
    // The factory presets of Voronoi. The default Contrast 50 and Bias 23 give a line of width 0.03 that fades over 0.02.
    public static class VoronoiPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Voronoi_Border", new VoronoiModel()),
            Preset.Named("Voronoi_Chebyshev", new VoronoiModel { Metric = new(VoronoiMetric.Chebyshev) }),
            Preset.Named("Voronoi_Dots", new VoronoiModel { Output = new(VoronoiOutput.Distance), Contrast = Of(20f), Bias = Of(6.5f) }),
            Preset.Named("Voronoi_Inside", new VoronoiModel
            {
                Output = new(VoronoiOutput.Inside), Inside = Of(4f), InsideFade = Of(1f), Contrast = Of(1f), Bias = Of(0f),
            }),
        };
    }
}
