// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Stylize)]
    public partial class Droste : TextureFilterBase
    {
        public Droste(PartFactory parts) : base(parts)
        {
            Center = parts.Make<ModulatableVector2>().Labeled(nameof(Center));
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
            Scale = parts.Modulatable<float>().Labeled(nameof(Scale));
            Strands = parts.Modulatable<float>().Labeled(nameof(Strands));
            Periodicity = parts.Modulatable<float>().Labeled(nameof(Periodicity));
            Phase = parts.Make<ModulatableVector2>().Labeled(nameof(Phase));

            // The order of the shader pins.
            Bindables = new() { Amount, Scale, Strands, Periodicity, Center.X, Center.Y, Phase.X, Phase.Y };
        }

        public ModulatableVector2 Center { get; }
        public ModulatableValue<float> Amount { get; }
        public ModulatableValue<float> Scale { get; }
        public ModulatableValue<float> Strands { get; }
        public ModulatableValue<float> Periodicity { get; }
        public ModulatableVector2 Phase { get; }

        [ObservableProperty]
        private bool spiralIsExpanded;
    }
}
