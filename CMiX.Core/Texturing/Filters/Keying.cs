// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public partial class Keying : TextureFilterBase
    {
        public Keying(PartFactory parts) : base(parts)
        {
            KeyColor = parts.Value<string>().Labeled(nameof(KeyColor));
            LumaWeight = parts.Modulatable<float>().Labeled(nameof(LumaWeight));
            Low = parts.Modulatable<float>().Labeled(nameof(Low));
            High = parts.Modulatable<float>().Labeled(nameof(High));
            Softness = parts.Modulatable<float>().Labeled(nameof(Softness));
            Invert = parts.Modulatable<float>().Labeled(nameof(Invert));
            Despill = parts.Modulatable<float>().Labeled(nameof(Despill));

            // The order of the shader pins.
            Bindables = new() { LumaWeight, Low, High, Softness, Invert, Despill };
            Colors = new() { KeyColor };
        }

        public GenericValue<string> KeyColor { get; set; }
        public ModulatableValue<float> LumaWeight { get; }
        public ModulatableValue<float> Low { get; }
        public ModulatableValue<float> High { get; }
        public ModulatableValue<float> Softness { get; }
        public ModulatableValue<float> Invert { get; }
        public ModulatableValue<float> Despill { get; }

        [ObservableProperty]
        private bool matteIsExpanded;
    }
}
