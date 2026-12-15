// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Sources
{
    // The factory presets of SolidColor. The one preset has the name of the old node.
    public static class SolidColorPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("AddonColor", new SolidColorModel()),
        };
    }
}
