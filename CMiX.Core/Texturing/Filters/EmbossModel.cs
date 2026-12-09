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
    public record EmbossModel : TextureFilterModel
    {
        public PrefabManagerModel HeightMapSelector { get; set; } = new();
        public GenericValueModel<TextureSpace> HeightSpace { get; set; } = new(TextureSpace.Tile);
        public GenericValueModel<Read> HeightRead { get; set; } = new(Shaders.Read.Length);
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Colored { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableVector3Model Direction { get; set; } = ModulatableVector3Model.Of(0.0f, -1.0f, 0.0f);
        public ModulatableValueModel<float> Radius { get; set; } = ModulatableValueModel<float>.Of(2.065f);
        public ModulatableValueModel<float> Mip { get; set; } = ModulatableValueModel<float>.Of(2.09f);
        public ModulatableValueModel<float> Sharpness { get; set; } = ModulatableValueModel<float>.Of(1.0f);

        public override IEnumerable<PrefabManagerModel> TextureSelectors() => new[] { HeightMapSelector };
    }
}
