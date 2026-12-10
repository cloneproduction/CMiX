// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Stylize)]
    public partial class Scanline : TextureFilterBase
    {
        public Scanline(PrefabService prefabService,
                        ModulatableValue<float> amount,
                        ModulatableValue<float> brightness,
                        ModulatableVector2 frequency,
                        ModulatableVector2 redShift,
                        ModulatableVector2 greenShift,
                        ModulatableVector2 blueShift,
                        Blend blend,
                        Transform2D transform2D,
                        GenericValue<SampleMode> sampleMode,
                        SamplerState samplerState,
                        ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Frequency = frequency;
            RedShift = redShift;
            GreenShift = greenShift;
            BlueShift = blueShift;
            Bindables = new List<ModulatableValue<float>>
            {
                amount, brightness,
                frequency.X, frequency.Y,
                redShift.X, redShift.Y,
                greenShift.X, greenShift.Y,
                blueShift.X, blueShift.Y
            };
            Amount.Labeled(nameof(Amount));
            Brightness.Labeled(nameof(Brightness));
            Frequency.Labeled(nameof(Frequency));
            RedShift.Labeled(nameof(RedShift));
            GreenShift.Labeled(nameof(GreenShift));
            BlueShift.Labeled(nameof(BlueShift));
        }

        public ModulatableValue<float> Amount => Bindables[0];
        public ModulatableValue<float> Brightness => Bindables[1];
        public ModulatableVector2 Frequency { get; }
        public ModulatableVector2 RedShift { get; }
        public ModulatableVector2 GreenShift { get; }
        public ModulatableVector2 BlueShift { get; }

        [ObservableProperty]
        private bool shiftIsExpanded;
    }
}
