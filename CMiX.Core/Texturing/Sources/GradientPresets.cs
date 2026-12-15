// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Colors;
using CMiX.Core.Presets;
using CMiX.Shaders;
using static CMiX.Core.Modulation.ModulatableValueModel<float>;

namespace CMiX.Core.Texturing.Sources
{
    // The factory presets of Gradient. Each preset has the name of an old node.
    public static class GradientPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Gradient", new GradientModel()),
            // The smoothstep from HaloColor white to BackgroundColor black, in nine stops.
            Preset.Named("AddonHalo", new GradientModel
            {
                Kind = new(GradientKind.Radial),
                Gamma = Of(2.2f),
                Ramp = RampOf(
                    new RampStop(0f, "#FFFFFFFF"),
                    new RampStop(0.125f, "#FFF4F4F4"),
                    new RampStop(0.25f, "#FFD7D7D7"),
                    new RampStop(0.375f, "#FFAEAEAE"),
                    new RampStop(0.5f, "#FF808080"),
                    new RampStop(0.625f, "#FF515151"),
                    new RampStop(0.75f, "#FF282828"),
                    new RampStop(0.875f, "#FF0B0B0B"),
                    new RampStop(1f, "#FF000000")),
            }),
            // The straight curve from HaloColor white to the clear BackgroundColor. The curve texture of the old node has no default.
            Preset.Named("AddonHalo_Gradient", new GradientModel
            {
                Kind = new(GradientKind.Radial),
                Gamma = Of(2.2f),
                Ramp = RampOf(new RampStop(0f, "#FFFFFFFF"), new RampStop(1f, "#00000000")),
            }),
        };

        private static GenericValueModel<Ramp> RampOf(params RampStop[] stops) => new(new Ramp(stops));
    }
}
