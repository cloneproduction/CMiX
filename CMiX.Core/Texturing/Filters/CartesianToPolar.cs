// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Distortion)]
    public partial class CartesianToPolar : TextureFilterBase
    {
        public CartesianToPolar(PartFactory parts) : base(parts)
        {
            Center = parts.Make<ModulatableVector2>().Labeled(nameof(Center));
            Amount = parts.Modulatable<float>().Labeled(nameof(Amount));
            Radius = parts.Modulatable<float>().Labeled(nameof(Radius));
            Repeats = parts.Modulatable<float>().Labeled(nameof(Repeats));
            Squeeze = parts.Modulatable<float>().Labeled(nameof(Squeeze));
            Zoom = parts.Modulatable<float>().Labeled(nameof(Zoom));
            Lens = parts.Modulatable<float>().Labeled(nameof(Lens));
            Twirl = parts.Modulatable<float>().Labeled(nameof(Twirl));
            Phase = parts.Make<ModulatableVector2>().Labeled(nameof(Phase));

            // The order of the shader pins.
            Bindables = new()
            {
                Amount, Radius, Repeats, Squeeze, Zoom, Lens, Twirl,
                Center.X, Center.Y, Phase.X, Phase.Y
            };
        }

        public ModulatableVector2 Center { get; }
        public ModulatableValue<float> Amount { get; }
        public ModulatableValue<float> Radius { get; }
        public ModulatableValue<float> Repeats { get; }
        public ModulatableValue<float> Squeeze { get; }
        public ModulatableValue<float> Zoom { get; }
        public ModulatableValue<float> Lens { get; }
        public ModulatableValue<float> Twirl { get; }
        public ModulatableVector2 Phase { get; }

        [ObservableProperty]
        private bool distanceIsExpanded;

        [ObservableProperty]
        private bool motionIsExpanded;
    }
}
