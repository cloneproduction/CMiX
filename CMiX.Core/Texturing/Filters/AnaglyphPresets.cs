// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Anaglyph.
    public static class AnaglyphPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("Anaglyph", new AnaglyphModel()),
        };

        private static Preset Factory(string name, AnaglyphModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
