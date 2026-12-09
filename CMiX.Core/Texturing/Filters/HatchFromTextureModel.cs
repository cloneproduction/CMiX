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
    public record HatchFromTextureModel : TextureFilterModel
    {
        public PrefabManagerModel HatchSelector { get; set; } = new();
        public GenericValueModel<string> Color { get; set; } = new("#FFBCBCBC");
        public ModulatableValueModel<float> Brightness { get; set; } = ModulatableValueModel<float>.Of(2.5f);
        public ModulatableValueModel<float> Size { get; set; } = ModulatableValueModel<float>.Of(8.0f);
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of(1.0f);

        public override IEnumerable<PrefabManagerModel> TextureSelectors() => new[] { HatchSelector };
    }
}
