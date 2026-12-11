// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Stylize)]
    public partial class ShiftRGB : TextureFilterBase
    {
        public ShiftRGB(PartFactory parts) : base(parts)
        {
            Shift = parts.Modulatable<float>().Labeled(nameof(Shift));
            Angle = parts.Modulatable<float>().Labeled(nameof(Angle));
            ChannelFactors = parts.Make<ModulatableVector3>().Labeled(nameof(ChannelFactors));
            Hue = parts.Modulatable<float>().Labeled(nameof(Hue));

            // The order of the shader pins.
            Bindables = new()
            {
                Shift, Angle, Hue,
                ChannelFactors.X, ChannelFactors.Y, ChannelFactors.Z
            };
        }

        public ModulatableValue<float> Shift { get; }
        public ModulatableValue<float> Angle { get; }
        public ModulatableVector3 ChannelFactors { get; }
        public ModulatableValue<float> Hue { get; }

        [ObservableProperty]
        private bool channelsIsExpanded;
    }
}
