// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using static CMiX.Core.Modulation.ModulatableValueModel<float>;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Ascii.
    public static class AsciiPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Default", new AsciiModel()),
            Preset.Named("Gray", new AsciiModel
            {
                Colorize = Of(0f),
            }),
            Preset.Named("Halftone Textured", new AsciiModel
            {
                GlyphCount = ModulatableValueModel<int>.Of(1), Size = Of(5.4f), Response = Of(1f),
            }),
        };
    }
}
