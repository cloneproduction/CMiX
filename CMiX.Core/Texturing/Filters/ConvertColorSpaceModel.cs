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
    public record ConvertColorSpaceModel : TextureFilterModel
    {
        public GenericValueModel<ConvertColorSpaceMode> Mode { get; set; } = new(ConvertColorSpaceMode.Decode);
        public GenericValueModel<TransferCurve> Curve { get; set; } = new(TransferCurve.Gamma);
        public ModulatableValueModel<float> Gamma { get; set; } = ModulatableValueModel<float>.Of("Gamma", 2.2f);
    }
}
