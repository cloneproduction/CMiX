// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of MapColor2D.
    public static class MapColor2DPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("MapColor 2D", new MapColor2DModel()),
        };

        private static Preset Factory(string name, MapColor2DModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
