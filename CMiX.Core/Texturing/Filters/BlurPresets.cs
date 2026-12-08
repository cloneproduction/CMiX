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
                Amount = Of("Amount", 0.25f), Samples = SamplesOf(48),
            }),
            Preset.Named("Blur No Mips", new BlurModel
            {
                Radius = Of("Radius", 136f), Samples = SamplesOf(64),
            }),
            Preset.Named("Blur Mips", new BlurModel
            {
                Mip = Of("Mip", 2.73f),
            }),
            Preset.Named("Blur Max", new BlurModel
            {
                Reduce = Of("Reduce", 1f), Radius = Of("Radius", 97f), Mip = Of("Mip", 3.45f), Samples = SamplesOf(32),
            }),
            Preset.Named("Dilate", new BlurModel
            {
                Reduce = Of("Reduce", 1f), ReduceBy = ReduceByOf(Shaders.ReduceBy.Pixel), Radius = Of("Radius", 1f), Samples = SamplesOf(9),
            }),
            Preset.Named("Erode", new BlurModel
            {
                Reduce = Of("Reduce", -1f), ReduceBy = ReduceByOf(Shaders.ReduceBy.Pixel), Radius = Of("Radius", 1f), Samples = SamplesOf(9),
            }),
        };

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);

        private static GenericValueModel<int> SamplesOf(int value) => new(value);

        private static GenericValueModel<ReduceBy> ReduceByOf(ReduceBy value) => new(value);
    }
}
