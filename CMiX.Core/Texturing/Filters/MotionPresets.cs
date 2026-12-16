// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using static CMiX.Core.Modulation.ModulatableValueModel<float>;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Motion. The values are for a 1080 composition.
    public static class MotionPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Blur Directional", new MotionModel()),
            Preset.Named("Blur Radial Pass", new MotionModel
            {
                Length = Of(0f), Zoom = Of(-0.69f), Spread = Of(0.71875f),
            }),
            Preset.Named("Blur Radial 3D", new MotionModel
            {
                Length = Of(0f), Spread = Of(0.015625f), Samples = ModulatableValueModel<int>.Of(32),
            }),
        };
    }
}
