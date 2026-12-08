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
    public record ColorMatrixModel : TextureFilterModel
    {
        public GenericValueModel<ColorSpace> Space { get; set; } = new(ColorSpace.RGB);
        public ModulatableVector4Model Row0 { get; set; } = ModulatableVector4Model.Of(1.0f, 0.0f, 0.0f, 0.0f);
        public ModulatableVector4Model Row1 { get; set; } = ModulatableVector4Model.Of(0.0f, 1.0f, 0.0f, 0.0f);
        public ModulatableVector4Model Row2 { get; set; } = ModulatableVector4Model.Of(0.0f, 0.0f, 1.0f, 0.0f);
        public ModulatableVector4Model Row3 { get; set; } = ModulatableVector4Model.Of(0.0f, 0.0f, 0.0f, 1.0f);
        public ModulatableVector4Model Offset { get; set; } = ModulatableVector4Model.Of(0.0f, 0.0f, 0.0f, 0.0f);
        public ModulatableValueModel<float> Clip { get; set; } = ModulatableValueModel<float>.Of("Clip", 1.0f);
    }
}
