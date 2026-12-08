// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Presets;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    // The factory presets of Kuwahara.
    public static class KuwaharaPresets
    {
        public static IReadOnlyList<Preset> All() => new[]
        {
            Preset.Named("Kuwahara", new KuwaharaModel()),
            Preset.Named("Papari", new KuwaharaModel
            {
                Radius = Of("Radius", 16f), Samples = SamplesOf(32), Mip = Of("Mip", 1f),
            }),
            Preset.Named("Polynomial Weighting", new KuwaharaModel
            {
                Weight = WeightOf(Shaders.KuwaharaWeight.Polynomial), Radius = Of("Radius", 16f), Samples = SamplesOf(32), Mip = Of("Mip", 1f),
            }),
        };

        private static ModulatableValueModel<float> Of(string label, float value) =>
            ModulatableValueModel<float>.Of(label, value);

        private static GenericValueModel<int> SamplesOf(int value) => new(value);

        private static GenericValueModel<KuwaharaWeight> WeightOf(KuwaharaWeight value) => new(value);
    }
}
