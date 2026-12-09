// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Blur.
    public static class BlurPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Blur", new BlurModel()),
            Preset.Named("Addon Blur", new BlurModel
            {
                Amount = Of(0.25f), Samples = ModulatableValueModel<int>.Of(48),
            }),
            Preset.Named("Blur No Mips", new BlurModel
            {
                Radius = Of(136f), Samples = ModulatableValueModel<int>.Of(64),
            }),
            Preset.Named("Blur Mips", new BlurModel
            {
                Mip = Of(2.73f),
            }),
            Preset.Named("Blur Max", new BlurModel
            {
                Reduce = Of(1f), Radius = Of(97f), Mip = Of(3.45f), Samples = ModulatableValueModel<int>.Of(32),
            }),
            Preset.Named("Dilate", new BlurModel
            {
                Reduce = Of(1f), ReduceBy = ReduceByOf(Shaders.ReduceBy.Pixel), Radius = Of(1f), Samples = ModulatableValueModel<int>.Of(9),
            }),
            Preset.Named("Erode", new BlurModel
            {
                Reduce = Of(-1f), ReduceBy = ReduceByOf(Shaders.ReduceBy.Pixel), Radius = Of(1f), Samples = ModulatableValueModel<int>.Of(9),
            }),
        };

        private static ModulatableValueModel<float> Of(float value) =>
            ModulatableValueModel<float>.Of(value);

        private static GenericValueModel<ReduceBy> ReduceByOf(ReduceBy value) => new(value);
    }
}
