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
    public record MapColor2DModel : TextureFilterModel
    {
        public PrefabManagerModel MapTextureSelector { get; set; } = new();
        public GenericValueModel<MapColor2DMode> Mode { get; set; } = new(MapColor2DMode.HueSaturation);
        public ModulatableVector2Model Start { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableVector2Model End { get; set; } = ModulatableVector2Model.Of(1.0f, 1.0f);
        public ModulatableValueModel<float> Soften { get; set; } = ModulatableValueModel<float>.Of(0.0f);

        public override IEnumerable<PrefabManagerModel> TextureSelectors() => new[] { MapTextureSelector };
    }
}
