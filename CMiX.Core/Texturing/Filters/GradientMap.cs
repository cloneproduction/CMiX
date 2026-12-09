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
    public partial class GradientMap : TextureFilterBase
    {
        public GradientMap(PrefabService prefabService,
                        GenericValue<Read> read,
                        ModulatableValue<float> low,
                        ModulatableValue<float> high,
                        ModulatableValue<float> blur,
                        GenericValue<Ramp> ramp,
                        ModulatableValue<float> cycles,
                        ModulatableValue<float> phase,
                        ModulatableValue<float> soften,
                        Blend blend,
                        Transform2D transform2D,
                        GenericValue<SampleMode> sampleMode,
                        SamplerState samplerState,
                        ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Read = read;
            Ramp = ramp.Labeled(nameof(Ramp));
            Bindables = new List<ModulatableValue<float>> { low, high, blur, cycles, phase, soften };
            Integers = new() { new EnumPin<Read>(Read.Labeled(nameof(Read))) };
            Low.Labeled(nameof(Low));
            High.Labeled(nameof(High));
            Blur.Labeled(nameof(Blur));
            Cycles.Labeled(nameof(Cycles));
            Phase.Labeled(nameof(Phase));
            Soften.Labeled(nameof(Soften));
        }

        public GenericValue<Read> Read { get; set; }
        public ModulatableValue<float> Low => Bindables[0];
        public ModulatableValue<float> High => Bindables[1];
        public ModulatableValue<float> Blur => Bindables[2];
        public GenericValue<Ramp> Ramp { get; set; }
        public ModulatableValue<float> Cycles => Bindables[3];
        public ModulatableValue<float> Phase => Bindables[4];
        public ModulatableValue<float> Soften => Bindables[5];

        [ObservableProperty]
        private bool rampIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new GradientMapModel
            {
                Read = (GenericValueModel<Read>)Read.ToModel(),
                Low = (ModulatableValueModel<float>)Low.ToModel(),
                High = (ModulatableValueModel<float>)High.ToModel(),
                Blur = (ModulatableValueModel<float>)Blur.ToModel(),
                Ramp = (GenericValueModel<Ramp>)Ramp.ToModel(),
                Cycles = (ModulatableValueModel<float>)Cycles.ToModel(),
                Phase = (ModulatableValueModel<float>)Phase.ToModel(),
                Soften = (ModulatableValueModel<float>)Soften.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (GradientMapModel)model;
            LoadBaseModel(m);
            Read.FromModel(m.Read);
            Low.FromModel(m.Low);
            High.FromModel(m.High);
            Blur.FromModel(m.Blur);
            Ramp.FromModel(m.Ramp);
            Cycles.FromModel(m.Cycles);
            Phase.FromModel(m.Phase);
            Soften.FromModel(m.Soften);
        }
    }
}
