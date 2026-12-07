// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Ascii.
    public static class AsciiPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("ASCII", new AsciiModel()),
            Factory("ASCII_Gray", new AsciiModel
            {
                Colorize = Of("Colorize", 0f),
            }),
            Factory("Halftone_Textured", new AsciiModel
            {
                GlyphCount = new GenericValueModel<int>(1), Size = Of("Size", 54f), Response = Of("Response", 1f),
            }),
        };

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);

        private static Preset Factory(string name, AsciiModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
