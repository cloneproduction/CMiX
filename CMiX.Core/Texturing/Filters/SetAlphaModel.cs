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
    public record SetAlphaModel : TextureFilterModel
    {
        public PrefabManagerModel TextureSelector { get; set; } = new();
        public GenericValueModel<TextureSpace> AlphaFromSpace { get; set; } = new(TextureSpace.Tile);
        public GenericValueModel<Read> Read { get; set; } = new(Shaders.Read.Red);
        public ModulatableValueModel<float> Invert { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Opacity { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public GenericValueModel<AlphaBlend> AlphaBlend { get; set; } = new(Shaders.AlphaBlend.Normal);
        public ModulatableValueModel<float> Premultiply { get; set; } = ModulatableValueModel<float>.Of(0.0f);

        public override IEnumerable<PrefabManagerModel> TextureSelectors() => new[] { TextureSelector };
    }
}
