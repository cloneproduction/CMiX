// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Stylize)]
    public class Lego : TextureFilterBase
    {
        public Lego(PartFactory parts) : base(parts)
        {
            Size = parts.Modulatable<float>().Labeled(nameof(Size));
            Levels = parts.Modulatable<float>().Labeled(nameof(Levels));
            Light = parts.Make<ModulatableVector2>().Labeled(nameof(Light));
            MaskBorder = parts.Modulatable<float>().Labeled(nameof(MaskBorder));
            HueJitter = parts.Modulatable<float>().Labeled(nameof(HueJitter));

            // The order of the shader pins.
            Bindables = new() { Size, Levels, MaskBorder, HueJitter, Light.X, Light.Y };
        }

        public ModulatableValue<float> Size { get; }
        public ModulatableValue<float> Levels { get; }
        public ModulatableVector2 Light { get; }
        public ModulatableValue<float> MaskBorder { get; }
        public ModulatableValue<float> HueJitter { get; }
    }
}
