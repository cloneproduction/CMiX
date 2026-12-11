// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Rendering)]
    public partial class NormalMap : TextureFilterBase
    {
        public NormalMap(PartFactory parts) : base(parts)
        {
            Read = parts.Value<Read>().Labeled(nameof(Read));
            Strength = parts.Modulatable<float>().Labeled(nameof(Strength));
            Radius = parts.Modulatable<float>().Labeled(nameof(Radius));
            Shape = parts.Modulatable<float>().Labeled(nameof(Shape));
            FlipY = parts.Modulatable<float>().Labeled(nameof(FlipY));
            Mip = parts.Modulatable<float>().Labeled(nameof(Mip));
            Levels = parts.Modulatable<int>().Labeled(nameof(Levels));

            // The order of the shader pins.
            Bindables = new() { Strength, Radius, Shape, FlipY, Mip };
            BindableIntegers = new() { Levels };
        }

        public GenericValue<Read> Read { get; set; }
        public ModulatableValue<float> Strength { get; }
        public ModulatableValue<float> Radius { get; }
        public ModulatableValue<float> Shape { get; }
        public ModulatableValue<float> FlipY { get; }
        public ModulatableValue<float> Mip { get; }
        public ModulatableValue<int> Levels { get; set; }

        [ObservableProperty]
        private bool fineIsExpanded;
    }
}
