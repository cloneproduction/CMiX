// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of ToneMappingFilmicU2.
    public static class ToneMappingFilmicU2Presets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("ToneMapping_Filmic_U2", new ToneMappingFilmicU2Model()),
        };
    }
}
