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
    [FilterCategory(FilterCategory.Distortion)]
    public partial class Wave : TextureFilterBase
    {
        public Wave(PrefabService prefabService,
                    ModulatableVector2 amplitude,
                    ModulatableVector2 frequency,
                    ModulatableVector2 phase,
                    ModulatableValue<float> angle,
                    ModulatableValue<float> direction,
                    ModulatableValue<float> sharpness,
                    ModulatableValue<float> skew,
                    ModulatableValue<int> octaves,
                    ModulatableValue<float> octaveScale,
                    ModulatableValue<float> noise,
                    ModulatableValue<float> noiseScale,
                    Blend blend,
                    Transform2D transform2D,
                    GenericValue<SampleMode> sampleMode,
                    SamplerState samplerState,
                    ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Amplitude = amplitude;
            Frequency = frequency;
            Phase = phase;
            Octaves = octaves;
            Bindables = new List<ModulatableValue<float>>
            {
                angle, direction, sharpness, skew, octaveScale, noise, noiseScale,
                amplitude.X, amplitude.Y, frequency.X, frequency.Y, phase.X, phase.Y
            };
            BindableIntegers = new() { Octaves };
            Amplitude.Labeled(nameof(Amplitude));
            Frequency.Labeled(nameof(Frequency));
            Phase.Labeled(nameof(Phase));
            Angle.Labeled(nameof(Angle));
            Direction.Labeled(nameof(Direction));
            Sharpness.Labeled(nameof(Sharpness));
            Skew.Labeled(nameof(Skew));
            Octaves.Labeled(nameof(Octaves));
            OctaveScale.Labeled(nameof(OctaveScale));
            Noise.Labeled(nameof(Noise));
            NoiseScale.Labeled(nameof(NoiseScale));
        }

        public ModulatableVector2 Amplitude { get; }
        public ModulatableVector2 Frequency { get; }
        public ModulatableVector2 Phase { get; }
        public ModulatableValue<float> Angle => Bindables[0];
        public ModulatableValue<float> Direction => Bindables[1];
        public ModulatableValue<float> Sharpness => Bindables[2];
        public ModulatableValue<float> Skew => Bindables[3];
        public ModulatableValue<int> Octaves { get; set; }
        public ModulatableValue<float> OctaveScale => Bindables[4];
        public ModulatableValue<float> Noise => Bindables[5];
        public ModulatableValue<float> NoiseScale => Bindables[6];

        [ObservableProperty]
        private bool shapeIsExpanded;

        [ObservableProperty]
        private bool octavesIsExpanded;

        [ObservableProperty]
        private bool noiseIsExpanded;
    }
}
