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
    public partial class Wave : TextureFilterBase
    {
        public Wave(PrefabService prefabService,
                    ModulatableValue<float> amplitude,
                    ModulatableValue<float> frequency,
                    ModulatableValue<float> phase,
                    ModulatableValue<float> angle,
                    ModulatableValue<float> direction,
                    ModulatableValue<float> cross,
                    ModulatableValue<float> sharpness,
                    ModulatableValue<float> skew,
                    GenericValue<int> octaves,
                    ModulatableValue<float> octaveScale,
                    ModulatableValue<float> noise,
                    ModulatableValue<float> noiseScale,
                    Blend blend,
                    Transform2D transform2D,
                    GenericValue<SampleMode> sampleMode,
                    ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, modulators)
        {
            Octaves = octaves;
            Bindables = new List<ModulatableValue<float>>
            {
                amplitude, frequency, phase, angle, direction, cross, sharpness, skew,
                octaveScale, noise, noiseScale
            };
        }

        public ModulatableValue<float> Amplitude => Bindables[0];
        public ModulatableValue<float> Frequency => Bindables[1];
        public ModulatableValue<float> Phase => Bindables[2];
        public ModulatableValue<float> Angle => Bindables[3];
        public ModulatableValue<float> Direction => Bindables[4];
        public ModulatableValue<float> Cross => Bindables[5];
        public ModulatableValue<float> Sharpness => Bindables[6];
        public ModulatableValue<float> Skew => Bindables[7];
        public GenericValue<int> Octaves { get; set; }
        public ModulatableValue<float> OctaveScale => Bindables[8];
        public ModulatableValue<float> Noise => Bindables[9];
        public ModulatableValue<float> NoiseScale => Bindables[10];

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
                Amplitude = (ModulatableValueModel<float>)Amplitude.ToModel(),
                Frequency = (ModulatableValueModel<float>)Frequency.ToModel(),
                Phase = (ModulatableValueModel<float>)Phase.ToModel(),
                Angle = (ModulatableValueModel<float>)Angle.ToModel(),
                Direction = (ModulatableValueModel<float>)Direction.ToModel(),
                Cross = (ModulatableValueModel<float>)Cross.ToModel(),
                Sharpness = (ModulatableValueModel<float>)Sharpness.ToModel(),
                Skew = (ModulatableValueModel<float>)Skew.ToModel(),
                Octaves = (GenericValueModel<int>)Octaves.ToModel(),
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
            Cross.FromModel(m.Cross);
            Sharpness.FromModel(m.Sharpness);
            Skew.FromModel(m.Skew);
            Octaves.FromModel(m.Octaves);
            OctaveScale.FromModel(m.OctaveScale);
            Noise.FromModel(m.Noise);
            NoiseScale.FromModel(m.NoiseScale);
        }
    }
}
