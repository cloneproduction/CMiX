// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public class ConvertColorSpace : TextureFilterBase
    {
        public ConvertColorSpace(PartFactory parts) : base(parts)
        {
            Mode = parts.Value<ConvertColorSpaceMode>().Labeled(nameof(Mode));
            Curve = parts.Value<TransferCurve>().Labeled(nameof(Curve));
            Gamma = parts.Modulatable<float>().Labeled(nameof(Gamma));

            // The order of the shader pins.
            Bindables = new() { Gamma };
        }

        public GenericValue<ConvertColorSpaceMode> Mode { get; set; }
        public GenericValue<TransferCurve> Curve { get; set; }
        public ModulatableValue<float> Gamma { get; }
    }
}
