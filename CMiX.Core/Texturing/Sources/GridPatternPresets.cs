// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;
using static CMiX.Core.Modulation.ModulatableValueModel<float>;

namespace CMiX.Core.Texturing.Sources
{
    // The factory presets of the Grid source, at 1920 by 1080. Hex keeps Line 2: the old default CellSize 5 covered every cell.
    public static class GridPatternPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Square", new GridPatternModel()),
            Preset.Named("Hex", new GridPatternModel
            {
                Size = Of(1.732f * 1080f / 3.5f), Stagger = Of(0.5f), RowHeight = Of(0.866f), Line = Of(2f), Softness = Of(0f),
            }),
        };
    }
}
