// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Colors;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public partial class Threshold : TextureFilterBase
    {
        public Threshold(PrefabService prefabService,
                        GenericValue<Read> read,
                        ModulatableValue<float> low,
                        ModulatableValue<float> high,
                        ModulatableValue<float> softness,
                        ModulatableValue<float> blur,
                        ModulatableValue<float> invert,
                        GenericValue<Ramp> ramp,
                        ModulatableValue<float> cycles,
                        ModulatableValue<float> phase,
                        Blend blend,
                        Transform2D transform2D,
                        GenericValue<SampleMode> sampleMode,
                        SamplerState samplerState,
                        ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Read = read;
            Ramp = ramp.Labeled(nameof(Ramp));
            Bindables = new List<ModulatableValue<float>> { low, high, softness, blur, invert, cycles, phase };
            Integers = new() { new EnumPin<Read>(Read.Labeled(nameof(Read))) };
            Low.Labeled(nameof(Low));
            High.Labeled(nameof(High));
            Softness.Labeled(nameof(Softness));
            Blur.Labeled(nameof(Blur));
            Invert.Labeled(nameof(Invert));
            Cycles.Labeled(nameof(Cycles));
            Phase.Labeled(nameof(Phase));
        }

        public GenericValue<Read> Read { get; set; }
        public ModulatableValue<float> Low => Bindables[0];
        public ModulatableValue<float> High => Bindables[1];
        public ModulatableValue<float> Softness => Bindables[2];
        public ModulatableValue<float> Blur => Bindables[3];
        public ModulatableValue<float> Invert => Bindables[4];
        public GenericValue<Ramp> Ramp { get; set; }
        public ModulatableValue<float> Cycles => Bindables[5];
        public ModulatableValue<float> Phase => Bindables[6];

        [ObservableProperty]
        private bool rampIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new ThresholdModel
            {
                Read = (GenericValueModel<Read>)Read.ToModel(),
                Low = (ModulatableValueModel<float>)Low.ToModel(),
                High = (ModulatableValueModel<float>)High.ToModel(),
                Softness = (ModulatableValueModel<float>)Softness.ToModel(),
                Blur = (ModulatableValueModel<float>)Blur.ToModel(),
                Invert = (ModulatableValueModel<float>)Invert.ToModel(),
                Ramp = (GenericValueModel<Ramp>)Ramp.ToModel(),
                Cycles = (ModulatableValueModel<float>)Cycles.ToModel(),
                Phase = (ModulatableValueModel<float>)Phase.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (ThresholdModel)model;
            LoadBaseModel(m);
            Read.FromModel(m.Read);
            Low.FromModel(m.Low);
            High.FromModel(m.High);
            Softness.FromModel(m.Softness);
            Blur.FromModel(m.Blur);
            Invert.FromModel(m.Invert);
            Ramp.FromModel(m.Ramp);
            Cycles.FromModel(m.Cycles);
            Phase.FromModel(m.Phase);
        }
    }
}
