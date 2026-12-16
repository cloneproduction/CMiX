// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using static CMiX.Core.Modulation.ModulatableValueModel<float>;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Spreading.
    public static class SpreadingPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Circle", new SpreadingModel()),
            Preset.Named("Linear", new SpreadingModel { Curve = Of(0f) }),
            Preset.Named("Random", new SpreadingModel { Curve = Of(0f), Jitter = Of(1f) }),
        };
    }
}
