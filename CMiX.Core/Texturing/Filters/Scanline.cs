// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Stylize)]
    public partial class Scanline : TextureFilterBase
    {
        public Scanline(PartFactory parts) : base(parts)
        {
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
            Brightness = parts.Modulatable<float>().Labeled(nameof(Brightness));
            Frequency = parts.Make<ModulatableVector2>().Labeled(nameof(Frequency));
            RedShift = parts.Make<ModulatableVector2>().Labeled(nameof(RedShift));
            GreenShift = parts.Make<ModulatableVector2>().Labeled(nameof(GreenShift));
            BlueShift = parts.Make<ModulatableVector2>().Labeled(nameof(BlueShift));

            // The order of the shader pins.
            Bindables = new()
            {
                Amount, Brightness,
                Frequency.X, Frequency.Y,
                RedShift.X, RedShift.Y,
                GreenShift.X, GreenShift.Y,
                BlueShift.X, BlueShift.Y
            };
        }

        public ModulatableValue<float> Amount { get; }
        public ModulatableValue<float> Brightness { get; }
        public ModulatableVector2 Frequency { get; }
        public ModulatableVector2 RedShift { get; }
        public ModulatableVector2 GreenShift { get; }
        public ModulatableVector2 BlueShift { get; }

        [ObservableProperty]
        private bool shiftIsExpanded;
    }
}
