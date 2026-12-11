// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public class Pulse : TextureFilterBase
    {
        public Pulse(PartFactory parts) : base(parts)
        {
            Center = parts.Modulatable<float>().Labeled(nameof(Center));
            SlopeWidth = parts.Modulatable<float>().Labeled(nameof(SlopeWidth));
            CenterWidth = parts.Modulatable<float>().Labeled(nameof(CenterWidth));
            Invert = parts.Value<bool>().Labeled(nameof(Invert));
            Channel = parts.Value<PulseChannel>().Labeled(nameof(Channel));

            // The order of the shader pins.
            Bindables = new() { Center, SlopeWidth, CenterWidth };
            Switches = new() { Invert };
        }

        public ModulatableValue<float> Center { get; }
        public ModulatableValue<float> SlopeWidth { get; }
        public ModulatableValue<float> CenterWidth { get; }
        public GenericValue<bool> Invert { get; set; }
        public GenericValue<PulseChannel> Channel { get; set; }
    }
}
