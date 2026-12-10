// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Transformation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Blur)]
    public partial class Blur : TextureFilterBase
    {
        public Blur(PartFactory parts) : base(parts)
        {
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
            Radius = parts.Modulatable<float>().Labeled(nameof(Radius));
            Samples = parts.Modulatable<int>().Labeled(nameof(Samples));
            Mip = parts.Modulatable<float>().Labeled(nameof(Mip));
            Reduce = parts.Modulatable<float>().Labeled(nameof(Reduce));
            ReduceBy = parts.Value<ReduceBy>().Labeled(nameof(ReduceBy));
            Read = parts.Value<Read>().Labeled(nameof(Read));
            Softness = parts.Modulatable<float>().Labeled(nameof(Softness));

            // The order of the shader pins.
            Bindables = new() { Amount, Radius, Mip, Reduce, Softness };
            BindableIntegers = new() { Samples };
        }

        public ModulatableValue<float> Amount { get; }
        public ModulatableValue<float> Radius { get; }
        public ModulatableValue<int> Samples { get; }
        public ModulatableValue<float> Mip { get; }
        public ModulatableValue<float> Reduce { get; }
        public GenericValue<ReduceBy> ReduceBy { get; }
        public GenericValue<Read> Read { get; }
        public ModulatableValue<float> Softness { get; }

        [ObservableProperty]
        private bool fineIsExpanded;

        [ObservableProperty]
        private bool reduceIsExpanded;
    }
}
