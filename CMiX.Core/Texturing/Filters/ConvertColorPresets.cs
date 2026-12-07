// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Presets;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of ConvertColor.
    public static class ConvertColorPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Factory("HSVtoRGB", new ConvertColorModel()),
            Factory("HSLtoRGB", new ConvertColorModel { From = new GenericValueModel<ColorSpace>(ColorSpace.HSL) }),
            Factory("RGBtoHSV", new ConvertColorModel
            {
                From = new GenericValueModel<ColorSpace>(ColorSpace.RGB), To = new GenericValueModel<ColorSpace>(ColorSpace.HSV),
            }),
            Factory("RGBtoHSL", new ConvertColorModel
            {
                From = new GenericValueModel<ColorSpace>(ColorSpace.RGB), To = new GenericValueModel<ColorSpace>(ColorSpace.HSL),
            }),
        };

        private static Preset Factory(string name, ConvertColorModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }
    }
}
