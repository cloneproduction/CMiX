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
    public record BackgroundSubtractionModel : TextureFilterModel
    {
        public PrefabManagerModel BackgroundSelector { get; set; } = new();
        public GenericValueModel<TextureSpace> BackgroundSpace { get; set; } = new(TextureSpace.Tile);
        public ModulatableValueModel<float> Threshold { get; set; } = ModulatableValueModel<float>.Of(0.05f);
        public ModulatableValueModel<float> Softness { get; set; } = ModulatableValueModel<float>.Of(0.05f);
        public ModulatableValueModel<float> Invert { get; set; } = ModulatableValueModel<float>.Of(0.0f);

        public override IEnumerable<PrefabManagerModel> TextureSelectors() => new[] { BackgroundSelector };
    }
}
