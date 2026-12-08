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
            Preset.Named("HSVtoRGB", new ConvertColorModel()),
            Preset.Named("HSLtoRGB", new ConvertColorModel { From = new GenericValueModel<ColorSpace>(ColorSpace.HSL) }),
            Preset.Named("RGBtoHSV", new ConvertColorModel
            {
                From = new GenericValueModel<ColorSpace>(ColorSpace.RGB), To = new GenericValueModel<ColorSpace>(ColorSpace.HSV),
            }),
            Preset.Named("RGBtoHSL", new ConvertColorModel
            {
                From = new GenericValueModel<ColorSpace>(ColorSpace.RGB), To = new GenericValueModel<ColorSpace>(ColorSpace.HSL),
            }),
        };
    }
}
