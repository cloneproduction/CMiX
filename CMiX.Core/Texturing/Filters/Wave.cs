// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Distortion)]
    public partial class Wave : TextureFilterBase
    {
        public Wave(PartFactory parts) : base(parts)
        {
            Amplitude = parts.Make<ModulatableVector2>().Labeled(nameof(Amplitude));
            Frequency = parts.Make<ModulatableVector2>().Labeled(nameof(Frequency));
            Phase = parts.Make<ModulatableVector2>().Labeled(nameof(Phase));
            Angle = parts.Modulatable<float>().Labeled(nameof(Angle));
            Direction = parts.Modulatable<float>().Labeled(nameof(Direction));
            Sharpness = parts.Modulatable<float>().Labeled(nameof(Sharpness));
            Skew = parts.Modulatable<float>().Labeled(nameof(Skew));
            Octaves = parts.Modulatable<int>().Labeled(nameof(Octaves));
            OctaveScale = parts.Modulatable<float>().Labeled(nameof(OctaveScale));
            Noise = parts.Modulatable<float>().Labeled(nameof(Noise));
            NoiseScale = parts.Modulatable<float>().Labeled(nameof(NoiseScale));

            // The order of the shader pins.
            Bindables = new()
            {
                Angle, Direction, Sharpness, Skew, OctaveScale, Noise, NoiseScale,
                Amplitude.X, Amplitude.Y, Frequency.X, Frequency.Y, Phase.X, Phase.Y
            };
            BindableIntegers = new() { Octaves };
        }

        public ModulatableVector2 Amplitude { get; }
        public ModulatableVector2 Frequency { get; }
        public ModulatableVector2 Phase { get; }
        public ModulatableValue<float> Angle { get; }
        public ModulatableValue<float> Direction { get; }
        public ModulatableValue<float> Sharpness { get; }
        public ModulatableValue<float> Skew { get; }
        public ModulatableValue<int> Octaves { get; set; }
        public ModulatableValue<float> OctaveScale { get; }
        public ModulatableValue<float> Noise { get; }
        public ModulatableValue<float> NoiseScale { get; }

        [ObservableProperty]
        private bool shapeIsExpanded;

        [ObservableProperty]
        private bool octavesIsExpanded;

        [ObservableProperty]
        private bool noiseIsExpanded;
    }
}
