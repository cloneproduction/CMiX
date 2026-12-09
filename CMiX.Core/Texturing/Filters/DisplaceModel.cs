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
    public record DisplaceModel : TextureFilterModel
    {
        public PrefabManagerModel TextureSelector { get; set; } = new();
        public GenericValueModel<TextureSpace> MapSpace { get; set; } = new(TextureSpace.Tile);
        public GenericValueModel<Read> MapRead { get; set; } = new(Read.Luma);
        public GenericValueModel<DisplaceMode> Mode { get; set; } = new(DisplaceMode.Vector);
        public ModulatableValueModel<float> Neutral { get; set; } = ModulatableValueModel<float>.Of(0.50196f);
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of(0.1f);
        public ModulatableValueModel<float> Angle { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Step { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Chromatic { get; set; } = ModulatableValueModel<float>.Of(0.0f);

        public override IEnumerable<PrefabManagerModel> TextureSelectors() => new[] { TextureSelector };
    }
}
