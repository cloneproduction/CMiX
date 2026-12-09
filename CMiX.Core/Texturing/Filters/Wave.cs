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

        public override IControlModel ToModel()
        {
            var model = new WaveModel
            {
                Amplitude = (ModulatableVector2Model)Amplitude.ToModel(),
                Frequency = (ModulatableVector2Model)Frequency.ToModel(),
                Phase = (ModulatableVector2Model)Phase.ToModel(),
                Angle = (ModulatableValueModel<float>)Angle.ToModel(),
                Direction = (ModulatableValueModel<float>)Direction.ToModel(),
                Sharpness = (ModulatableValueModel<float>)Sharpness.ToModel(),
                Skew = (ModulatableValueModel<float>)Skew.ToModel(),
                Octaves = (ModulatableValueModel<int>)Octaves.ToModel(),
                OctaveScale = (ModulatableValueModel<float>)OctaveScale.ToModel(),
                Noise = (ModulatableValueModel<float>)Noise.ToModel(),
                NoiseScale = (ModulatableValueModel<float>)NoiseScale.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (WaveModel)model;
            LoadBaseModel(m);
            Amplitude.FromModel(m.Amplitude);
            Frequency.FromModel(m.Frequency);
            Phase.FromModel(m.Phase);
            Angle.FromModel(m.Angle);
            Direction.FromModel(m.Direction);
            Sharpness.FromModel(m.Sharpness);
            Skew.FromModel(m.Skew);
            Octaves.FromModel(m.Octaves);
            OctaveScale.FromModel(m.OctaveScale);
            Noise.FromModel(m.Noise);
            NoiseScale.FromModel(m.NoiseScale);
        }
    }
}
