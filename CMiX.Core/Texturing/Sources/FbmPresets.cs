// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;
using static CMiX.Core.Modulation.ModulatableValueModel<float>;

namespace CMiX.Core.Texturing.Sources
{
    // The factory presets of Fbm.
    public static class FbmPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Default", new FbmModel()),
            Preset.Named("Ridged", new FbmModel { Ridged = Of(1f) }),
        };
    }
}
