// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Presets;
using CMiX.Shaders;
using static CMiX.Core.Modulation.ModulatableValueModel<float>;

namespace CMiX.Core.Texturing.Sources
{
    // The factory presets of Noise.
    public static class NoisePresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Noise", new NoiseModel()),
            Preset.Named("Grain_Source", new NoiseModel
            {
                Scale = Of(8f), Kind = new(NoiseKind.White), ColorA = new("#FF000000"), ColorB = new("#FF00FF00"),
            }),
        };
    }
}
