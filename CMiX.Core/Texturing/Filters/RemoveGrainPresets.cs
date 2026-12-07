// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of RemoveGrain. The values are for a 1080 composition.
    public static class RemoveGrainPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("RemoveGrain", new RemoveGrainModel()),
        };

        private static Preset Factory(string name, RemoveGrainModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
