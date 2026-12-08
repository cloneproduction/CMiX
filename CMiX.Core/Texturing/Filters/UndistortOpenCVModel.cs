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
    public record UndistortOpenCVModel : TextureFilterModel
    {
        public ModulatableVector2Model FocalLength { get; set; } = ModulatableVector2Model.Of(1920.0f, 1920.0f);
        public ModulatableVector2Model OpticalCenter { get; set; } = ModulatableVector2Model.Of(960.0f, 540.0f);
        public ModulatableVector3Model RadialCoefficients { get; set; } = ModulatableVector3Model.Of(0.0f, 0.0f, 0.0f);
        public ModulatableVector2Model TangentialCoefficients { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public GenericValueModel<PixelCenter> PixelCenter { get; set; } = new(Shaders.PixelCenter.Integer);
    }
}
