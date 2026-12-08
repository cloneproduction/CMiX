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
    public record MuffyModel : TextureFilterModel
    {
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of("Amount", 5.0f);
        public ModulatableVector2Model Frequency { get; set; } = ModulatableVector2Model.Of(1.79f, 3.18f);
        public ModulatableVector2Model Phase { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
    }
}
