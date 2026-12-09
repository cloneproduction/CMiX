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
    public record ColorEncoderLUTZModel : TextureFilterModel
    {
        public PrefabManagerModel LutSelector { get; set; } = new();
        public ModulatableValueModel<float> Size { get; set; } = ModulatableValueModel<float>.Of(32.0f);

        public override IEnumerable<PrefabManagerModel> TextureSelectors() => new[] { LutSelector };
    }
}
