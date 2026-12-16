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
    public record MosaicModel : TextureFilterModel
    {
        public ModulatableVector2Model CellSize { get; set; } = ModulatableVector2Model.Of(3.2f, 3.2f);
        public ModulatableValueModel<float> Stagger { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> GridAngle { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Sides { get; set; } = ModulatableValueModel<float>.Of(4.0f);
        public ModulatableValueModel<float> Roundness { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Star { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> ShapeStretch { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> ShapeAngle { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> ShapeSize { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Edge { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> EdgeGlow { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public GenericValueModel<Read> SizeBy { get; set; } = new(Shaders.Read.Luma);
        public ModulatableValueModel<float> SizeResponse { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public GenericValueModel<string> Background { get; set; } = new("#00000000");
        public ModulatableValueModel<float> Flatten { get; set; } = ModulatableValueModel<float>.Of(1.0f);
        public ModulatableValueModel<float> Jitter { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Repeat { get; set; } = ModulatableValueModel<float>.Of(0.0f);
        public ModulatableValueModel<float> Mirror { get; set; } = ModulatableValueModel<float>.Of(0.0f);
    }
}
