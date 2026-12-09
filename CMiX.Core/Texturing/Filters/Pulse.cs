// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public class Pulse : TextureFilterBase
    {
        public Pulse(PrefabService prefabService,
                     ModulatableValue<float> center,
                     ModulatableValue<float> slopeWidth,
                     ModulatableValue<float> centerWidth,
                     GenericValue<bool> invert,
                     GenericValue<PulseChannel> channel,
                     Blend blend,
                     Transform2D transform2D,
                     GenericValue<SampleMode> sampleMode,
                     SamplerState samplerState,
                     ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Invert = invert;
            Channel = channel;

            Bindables = new List<ModulatableValue<float>> { center, slopeWidth, centerWidth };
            Integers = new() { new EnumPin<PulseChannel>(Channel.Labeled(nameof(Channel))) };
            Switches = new() { Invert.Labeled(nameof(Invert)) };
            Center.Labeled(nameof(Center));
            SlopeWidth.Labeled(nameof(SlopeWidth));
            CenterWidth.Labeled(nameof(CenterWidth));
        }

        public ModulatableValue<float> Center => Bindables[0];
        public ModulatableValue<float> SlopeWidth => Bindables[1];
        public ModulatableValue<float> CenterWidth => Bindables[2];
        public GenericValue<bool> Invert { get; set; }
        public GenericValue<PulseChannel> Channel { get; set; }

        public override IControlModel ToModel()
        {
            var model = new PulseModel
            {
                Center = (ModulatableValueModel<float>)Center.ToModel(),
                SlopeWidth = (ModulatableValueModel<float>)SlopeWidth.ToModel(),
                CenterWidth = (ModulatableValueModel<float>)CenterWidth.ToModel(),
                Invert = (GenericValueModel<bool>)Invert.ToModel(),
                Channel = (GenericValueModel<PulseChannel>)Channel.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (PulseModel)model;
            LoadBaseModel(m);
            Center.FromModel(m.Center);
            SlopeWidth.FromModel(m.SlopeWidth);
            CenterWidth.FromModel(m.CenterWidth);
            Invert.FromModel(m.Invert);
            Channel.FromModel(m.Channel);
        }
    }
}
