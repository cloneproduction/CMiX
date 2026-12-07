// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of CRT.
    public static class CRTPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("CRT", new CRTModel()),
        };

        private static Preset Factory(string name, CRTModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
