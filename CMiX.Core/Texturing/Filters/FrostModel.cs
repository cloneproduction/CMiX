// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    public record FrostModel : TextureFilterModel
    {
        public PrefabManagerModel NoiseMapSelector { get; set; } = new();
        public ModulatableVector2Model Radius { get; set; } = ModulatableVector2Model.Of(10.0f, 10.0f);
        public ModulatableValueModel<int> Seed { get; set; } = ModulatableValueModel<int>.Of(0);
        public ModulatableValueModel<float> Frequency { get; set; } = ModulatableValueModel<float>.Of(3.0f);

        public override IEnumerable<PrefabManagerModel> TextureSelectors() => new[] { NoiseMapSelector };
    }
}
