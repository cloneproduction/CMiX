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
    public record TunnelsModel : TextureFilterModel
    {
        public GenericValueModel<TunnelKind> Kind { get; set; } = new(TunnelKind.Square);
        public ModulatableVector2Model Center { get; set; } = ModulatableVector2Model.Of(0.0f, 0.0f);
        public ModulatableValueModel<float> Amount { get; set; } = ModulatableValueModel<float>.Of("Amount", 1.0f);
        public ModulatableValueModel<float> Angle { get; set; } = ModulatableValueModel<float>.Of("Angle", 0.0f);
        public ModulatableValueModel<float> Distance { get; set; } = ModulatableValueModel<float>.Of("Distance", 0.5f);
        public ModulatableValueModel<float> Phase { get; set; } = ModulatableValueModel<float>.Of("Phase", 0.5f);
        public ModulatableValueModel<float> Offset { get; set; } = ModulatableValueModel<float>.Of("Offset", 0.0f);
        public ModulatableValueModel<float> FogDistance { get; set; } = ModulatableValueModel<float>.Of("Fog Distance", 0.5f);
        public GenericValueModel<string> FogColor { get; set; } = new("#00000000");
    }
}
