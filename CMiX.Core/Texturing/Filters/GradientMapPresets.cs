// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Colors;
using CMiX.Core.Presets;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of GradientMap.
    public static class GradientMapPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("Gradient Map", new GradientMapModel()),
            Factory("Wave Display", new GradientMapModel
            {
                Ramp = RampOf(new RampStop(0f, "#FF000000"), new RampStop(1f, "#FFFFFFFF")),
            }),
            Factory("Colorama", new GradientMapModel
            {
                Ramp = RampOf(
                    new RampStop(0f, "#FFFF0000"),
                    new RampStop(0.1667f, "#FFFFFF00"),
                    new RampStop(0.3333f, "#FF00FF00"),
                    new RampStop(0.5f, "#FF00FFFF"),
                    new RampStop(0.6667f, "#FF0000FF"),
                    new RampStop(0.8333f, "#FFFF00FF"),
                    new RampStop(1f, "#FFFF0000")),
            }),
            Factory("Colorize", new GradientMapModel
            {
                Read = ReadOf(Shaders.Read.Length),
                Ramp = RampOf(new RampStop(0f, "#FF000000"), new RampStop(0.5f, "#FFFFFFFF"), new RampStop(1f, "#FFFFFFFF")),
            }),
            Factory("Tri Color", new GradientMapModel
            {
                Ramp = RampOf(new RampStop(0f, "#FF000000"), new RampStop(0.5f, "#FFFFFFFF"), new RampStop(1f, "#FFFFFFFF")),
            }),
            Factory("Map Luma", new GradientMapModel()),
            Factory("Map Red", new GradientMapModel { Read = ReadOf(Shaders.Read.Red) }),
            Factory("Map Green", new GradientMapModel { Read = ReadOf(Shaders.Read.Green) }),
            Factory("Map Blue", new GradientMapModel { Read = ReadOf(Shaders.Read.Blue) }),
            Factory("Map Alpha", new GradientMapModel { Read = ReadOf(Shaders.Read.Alpha) }),
            Factory("Map Hue", new GradientMapModel { Read = ReadOf(Shaders.Read.Hue) }),
            Factory("Map Saturation", new GradientMapModel { Read = ReadOf(Shaders.Read.Saturation) }),
            Factory("Map Value", new GradientMapModel { Read = ReadOf(Shaders.Read.Value) }),
        };

        private static Preset Factory(string name, GradientMapModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }

        private static GenericValueModel<Read> ReadOf(Read value) => new(value);

        private static GenericValueModel<Ramp> RampOf(params RampStop[] stops) => new(new Ramp(stops));
    }
}
