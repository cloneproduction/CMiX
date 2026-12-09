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
    [FilterCategory(FilterCategory.Stylize)]
    public partial class Edge : TextureFilterBase
    {
        public Edge(PrefabService prefabService,
                    GenericValue<EdgeMethod> method,
                    ModulatableValue<float> radius,
                    ModulatableValue<float> mip,
                    ModulatableValue<float> gain,
                    ModulatableValue<float> threshold,
                    ModulatableValue<float> softness,
                    ModulatableValue<float> invert,
                    GenericValue<Ramp> ramp,
                    ModulatableValue<float> cycles,
                    ModulatableValue<float> phase,
                    ModulatableValue<float> desaturate,
                    Blend blend,
                    Transform2D transform2D,
                    GenericValue<SampleMode> sampleMode,
                    SamplerState samplerState,
                    ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Method = method;
            Ramp = ramp.Labeled(nameof(Ramp));
            Bindables = new List<ModulatableValue<float>> { radius, mip, gain, threshold, softness, invert, cycles, phase, desaturate };
            Integers = new() { new EnumPin<EdgeMethod>(Method.Labeled(nameof(Method))) };
            Radius.Labeled(nameof(Radius));
            Mip.Labeled(nameof(Mip));
            Gain.Labeled(nameof(Gain));
            Threshold.Labeled(nameof(Threshold));
            Softness.Labeled(nameof(Softness));
            Invert.Labeled(nameof(Invert));
            Cycles.Labeled(nameof(Cycles));
            Phase.Labeled(nameof(Phase));
            Desaturate.Labeled(nameof(Desaturate));
        }

        public GenericValue<EdgeMethod> Method { get; set; }
        public ModulatableValue<float> Radius => Bindables[0];
        public ModulatableValue<float> Mip => Bindables[1];
        public ModulatableValue<float> Gain => Bindables[2];
        public ModulatableValue<float> Threshold => Bindables[3];
        public ModulatableValue<float> Softness => Bindables[4];
        public ModulatableValue<float> Invert => Bindables[5];
        public GenericValue<Ramp> Ramp { get; set; }
        public ModulatableValue<float> Cycles => Bindables[6];
        public ModulatableValue<float> Phase => Bindables[7];
        public ModulatableValue<float> Desaturate => Bindables[8];

        [ObservableProperty]
        private bool rampIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new EdgeModel
            {
                Method = (GenericValueModel<EdgeMethod>)Method.ToModel(),
                Radius = (ModulatableValueModel<float>)Radius.ToModel(),
                Mip = (ModulatableValueModel<float>)Mip.ToModel(),
                Gain = (ModulatableValueModel<float>)Gain.ToModel(),
                Threshold = (ModulatableValueModel<float>)Threshold.ToModel(),
                Softness = (ModulatableValueModel<float>)Softness.ToModel(),
                Invert = (ModulatableValueModel<float>)Invert.ToModel(),
                Ramp = (GenericValueModel<Ramp>)Ramp.ToModel(),
                Cycles = (ModulatableValueModel<float>)Cycles.ToModel(),
                Phase = (ModulatableValueModel<float>)Phase.ToModel(),
                Desaturate = (ModulatableValueModel<float>)Desaturate.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (EdgeModel)model;
            LoadBaseModel(m);
            Method.FromModel(m.Method);
            Radius.FromModel(m.Radius);
            Mip.FromModel(m.Mip);
            Gain.FromModel(m.Gain);
            Threshold.FromModel(m.Threshold);
            Softness.FromModel(m.Softness);
            Invert.FromModel(m.Invert);
            Ramp.FromModel(m.Ramp);
            Cycles.FromModel(m.Cycles);
            Phase.FromModel(m.Phase);
            Desaturate.FromModel(m.Desaturate);
        }
    }
}
