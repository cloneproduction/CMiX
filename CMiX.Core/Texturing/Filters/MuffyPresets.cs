// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Muffy.
    public static class MuffyPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("Muffy", new MuffyModel()),
        };

        private static Preset Factory(string name, MuffyModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
