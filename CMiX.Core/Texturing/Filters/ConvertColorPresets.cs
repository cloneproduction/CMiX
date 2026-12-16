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
            Preset.Named("HSV to RGB", new ConvertColorModel()),
            Preset.Named("HSL to RGB", new ConvertColorModel { From = new GenericValueModel<ColorSpace>(ColorSpace.HSL) }),
            Preset.Named("RGB to HSV", new ConvertColorModel
            {
                From = new GenericValueModel<ColorSpace>(ColorSpace.RGB), To = new GenericValueModel<ColorSpace>(ColorSpace.HSV),
            }),
            Preset.Named("RGB to HSL", new ConvertColorModel
            {
                From = new GenericValueModel<ColorSpace>(ColorSpace.RGB), To = new GenericValueModel<ColorSpace>(ColorSpace.HSL),
            }),
        };
    }
}
