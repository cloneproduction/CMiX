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
    public record MetallicaModel : TextureFilterModel
    {
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of("Amount", 1.0f);
        public GenericValueModel<string> ColorA { get; set; } = new("#FFCBFEFA");
        public GenericValueModel<string> ColorB { get; set; } = new("#FFC7AC4B");
        public ModulatableVector2Model Angle { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableVector2Model BumpAmount { get; set; } = ModulatableVector2Model.Of(1.0f, 1.0f);
        public ModulatableVector2Model BumpGamma { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableVector2Model Brightness { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableValueModel<float> Emboss { get; set; } = ModulatableValueModel<float>.Of("Emboss", 1.0f);
        public ModulatableValueModel<float> Shape { get; set; } = ModulatableValueModel<float>.Of("Shape", 0.0f);
        public ModulatableValueModel<float> Mip { get; set; } = ModulatableValueModel<float>.Of("Mip", 10.9f);
    }
}
