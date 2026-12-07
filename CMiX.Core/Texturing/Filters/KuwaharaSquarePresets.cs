// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of KuwaharaSquare.
    public static class KuwaharaSquarePresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("Kuwahara", new KuwaharaSquareModel()),
        };

        private static Preset Factory(string name, KuwaharaSquareModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
