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
    [FilterCategory(FilterCategory.Stylize)]
    public partial class ShiftRGB : TextureFilterBase
    {
        public ShiftRGB(PrefabService prefabService,
                        ModulatableValue<float> shift,
                        ModulatableValue<float> angle,
                        ModulatableVector3 channelFactors,
                        ModulatableValue<float> hue,
                        Blend blend,
                        Transform2D transform2D,
                        GenericValue<SampleMode> sampleMode,
                        SamplerState samplerState,
                        ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            ChannelFactors = channelFactors;
            Bindables = new List<ModulatableValue<float>>
            {
                shift, angle, hue,
                channelFactors.X, channelFactors.Y, channelFactors.Z
            };
            Shift.Labeled(nameof(Shift));
            Angle.Labeled(nameof(Angle));
            ChannelFactors.Labeled(nameof(ChannelFactors));
            Hue.Labeled(nameof(Hue));
        }

        public ModulatableValue<float> Shift => Bindables[0];
        public ModulatableValue<float> Angle => Bindables[1];
        public ModulatableVector3 ChannelFactors { get; }
        public ModulatableValue<float> Hue => Bindables[2];

        [ObservableProperty]
        private bool channelsIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new ShiftRGBModel
            {
                Shift = (ModulatableValueModel<float>)Shift.ToModel(),
                Angle = (ModulatableValueModel<float>)Angle.ToModel(),
                ChannelFactors = (ModulatableVector3Model)ChannelFactors.ToModel(),
                Hue = (ModulatableValueModel<float>)Hue.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (ShiftRGBModel)model;
            LoadBaseModel(m);
            Shift.FromModel(m.Shift);
            Angle.FromModel(m.Angle);
            ChannelFactors.FromModel(m.ChannelFactors);
            Hue.FromModel(m.Hue);
        }
    }
}
