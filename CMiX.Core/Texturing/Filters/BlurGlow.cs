// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Blur)]
    public class BlurGlow : TextureFilterBase
    {
        public BlurGlow(PartFactory parts) : base(parts)
        {
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
            Mip = parts.Modulatable<float>().Labeled(nameof(Mip));
            Shape = parts.Modulatable<float>().Labeled(nameof(Shape));
            Brightness = parts.Modulatable<float>().Labeled(nameof(Brightness));
            GlowAlpha = parts.Modulatable<float>().Labeled(nameof(GlowAlpha));

            // The order of the shader pins.
            Bindables = new() { Amount, Mip, Shape, Brightness, GlowAlpha };
        }

        public ModulatableValue<float> Amount { get; }
        public ModulatableValue<float> Mip { get; }
        public ModulatableValue<float> Shape { get; }
        public ModulatableValue<float> Brightness { get; }
        public ModulatableValue<float> GlowAlpha { get; }
    }
}
