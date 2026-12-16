// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;
using static CMiX.Core.Modulation.ModulatableValueModel<float>;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Mirror. Each preset keeps one side of the center line.
    public static class MirrorPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Right", new MirrorModel()),
            Preset.Named("Left", new MirrorModel { Angle = Of(0.5f) }),
            Preset.Named("Top", new MirrorModel { Angle = Of(0.25f) }),
            Preset.Named("Bottom", new MirrorModel { Angle = Of(0.75f) }),
        };
    }
}
