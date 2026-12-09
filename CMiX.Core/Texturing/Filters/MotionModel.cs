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
    public record MotionModel : TextureFilterModel
    {
        public PrefabManagerModel FlowMapSelector { get; set; } = new();
        public ModulatableValueModel<float> Length { get; set; } = ModulatableValueModel<float>.Of(0.2222f);
        public ModulatableValueModel<float> Angle { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Zoom { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Spin { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Flow { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public GenericValueModel<TextureSpace> FlowSpace { get; set; } = new(TextureSpace.Tile);
        public ModulatableValueModel<float> FlowNeutral { get; set; } = ModulatableValueModel<float>.Of(0.50196f);
        public ModulatableVector2Model Center { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableValueModel<int> Samples { get; set; } = ModulatableValueModel<int>.Of(16);
        public ModulatableValueModel<float> Mip { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Spread { get; set; } = ModulatableValueModel<float>.Of(0.21875f);
        public ModulatableValueModel<float> Softness { get; set; } = ModulatableValueModel<float>.Of(0.0f);

        public override IEnumerable<PrefabManagerModel> TextureSelectors() => new[] { FlowMapSelector };
    }
}
