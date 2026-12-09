// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Sharpen.
    public static class SharpenPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("UnsharpMask", new SharpenModel()),
            Preset.Named("Sharpen", new SharpenModel
            {
                Amount = Of("Amount", 6f), Combine = new GenericValueModel<SharpenCombine>(SharpenCombine.Multiply),
                Levels = ModulatableValueModel<int>.Of("Levels", 1), Shape = Of("Shape", 0f),
            }),
        };

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);
    }
}
