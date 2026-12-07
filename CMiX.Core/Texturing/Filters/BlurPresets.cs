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
            Factory("Blur", new BlurModel()),
            Factory("Addon Blur", new BlurModel
            {
                Amount = Of("Amount", 0.3f), Samples = SamplesOf(48),
            }),
            Factory("Blur No Mips", new BlurModel
            {
                Amount = Of("Amount", 0.3f), Radius = Of("Radius", 30f), Samples = SamplesOf(64),
            }),
            Factory("Blur Mips", new BlurModel
            {
                Amount = Of("Amount", 0.3f), Mip = Of("Mip", 3f),
            }),
            Factory("Blur Max", new BlurModel
            {
                Reduce = Of("Reduce", 1f), Radius = Of("Radius", 24f), Mip = Of("Mip", 1f), Samples = SamplesOf(32),
            }),
            Factory("Dilate", new BlurModel
            {
                Reduce = Of("Reduce", 1f), ReduceBy = ReduceByOf(Shaders.ReduceBy.Pixel), Radius = Of("Radius", 3f), Samples = SamplesOf(49),
            }),
            Factory("Erode", new BlurModel
            {
                Reduce = Of("Reduce", -1f), ReduceBy = ReduceByOf(Shaders.ReduceBy.Pixel), Radius = Of("Radius", 3f), Samples = SamplesOf(49),
            }),
        };

        private static Preset Factory(string name, BlurModel model)
        {
            model.PresetName = name;
            return new Preset(name, model);
        }

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);

        private static GenericValueModel<int> SamplesOf(int value) => new(value);

        private static GenericValueModel<ReduceBy> ReduceByOf(ReduceBy value) => new(value);
    }
}
