// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Distortion)]
    public partial class Lens : TextureFilterBase
    {
        public Lens(PartFactory parts) : base(parts)
        {
            Center = parts.Make<ModulatableVector2>().Labeled(nameof(Center));
            Radius = parts.Modulatable<float>().Labeled(nameof(Radius));
            Softness = parts.Modulatable<float>().Labeled(nameof(Softness));
            Twirl = parts.Modulatable<float>().Labeled(nameof(Twirl));
            Magnify = parts.Make<ModulatableVector2>().Labeled(nameof(Magnify));
            Rings = parts.Modulatable<float>().Labeled(nameof(Rings));
            RingCount = parts.Modulatable<float>().Labeled(nameof(RingCount));
            RingPhase = parts.Modulatable<float>().Labeled(nameof(RingPhase));

            // The order of the shader pins.
            Bindables = new()
            {
                Radius, Softness, Twirl, Rings, RingCount, RingPhase,
                Center.X, Center.Y, Magnify.X, Magnify.Y
            };
        }

        public ModulatableVector2 Center { get; }
        public ModulatableValue<float> Radius { get; }
        public ModulatableValue<float> Softness { get; }
        public ModulatableValue<float> Twirl { get; }
        public ModulatableVector2 Magnify { get; }
        public ModulatableValue<float> Rings { get; }
        public ModulatableValue<float> RingCount { get; }
        public ModulatableValue<float> RingPhase { get; }

        [ObservableProperty]
        private bool twirlIsExpanded;

        [ObservableProperty]
        private bool ringsIsExpanded;
    }
}
