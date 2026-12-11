// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public class Anaglyph : TextureFilterBase
    {
        public Anaglyph(PartFactory parts) : base(parts)
        {
            Shift = parts.Modulatable<float>().Labeled(nameof(Shift));
            Neutral = parts.Modulatable<float>().Labeled(nameof(Neutral));
            DepthRead = parts.Value<Read>().Labeled(nameof(DepthRead));
            Mip = parts.Modulatable<float>().Labeled(nameof(Mip));

            // The order of the shader pins.
            Bindables = new() { Shift, Neutral, Mip };
        }

        public ModulatableValue<float> Shift { get; }
        public ModulatableValue<float> Neutral { get; }
        public GenericValue<Read> DepthRead { get; set; }
        public ModulatableValue<float> Mip { get; }
    }
}
