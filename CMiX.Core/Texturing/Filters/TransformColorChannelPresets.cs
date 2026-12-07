// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of TransformColorChannel.
    public static class TransformColorChannelPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("TransformColorChannel", new TransformColorChannelModel()),
        };

        private static Preset Factory(string name, TransformColorChannelModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
