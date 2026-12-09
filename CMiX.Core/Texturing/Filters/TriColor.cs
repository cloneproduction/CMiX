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
    public class TriColor : TextureFilterBase
    {
        public TriColor(PrefabService prefabService,
                        GenericValue<string> colorA,
                        GenericValue<string> colorB,
                        GenericValue<string> colorC,
                        ModulatableValue<float> smooth,
                        ModulatableValue<float> center,
                        GenericValue<bool> singleChannel,
                        GenericValue<bool> clampColor,
                        Blend blend,
                        Transform2D transform2D,
                        GenericValue<SampleMode> sampleMode,
                        SamplerState samplerState,
                        ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            ColorA = colorA;
            ColorB = colorB;
            ColorC = colorC;
            SingleChannel = singleChannel;
            ClampColor = clampColor;

            Bindables = new List<ModulatableValue<float>> { smooth, center };
            Colors = new() { ColorA.Labeled(nameof(ColorA)), ColorB.Labeled(nameof(ColorB)), ColorC.Labeled(nameof(ColorC)) };
            Switches = new() { SingleChannel.Labeled(nameof(SingleChannel)), ClampColor.Labeled(nameof(ClampColor)) };
            Smooth.Labeled(nameof(Smooth));
            Center.Labeled(nameof(Center));
        }

        public ModulatableValue<float> Smooth => Bindables[0];
        public ModulatableValue<float> Center => Bindables[1];
        public GenericValue<string> ColorA { get; set; }
        public GenericValue<string> ColorB { get; set; }
        public GenericValue<string> ColorC { get; set; }
        public GenericValue<bool> SingleChannel { get; set; }
        public GenericValue<bool> ClampColor { get; set; }

        public override IControlModel ToModel()
        {
            var model = new TriColorModel
            {
                ColorA = (GenericValueModel<string>)ColorA.ToModel(),
                ColorB = (GenericValueModel<string>)ColorB.ToModel(),
                ColorC = (GenericValueModel<string>)ColorC.ToModel(),
                SingleChannel = (GenericValueModel<bool>)SingleChannel.ToModel(),
                ClampColor = (GenericValueModel<bool>)ClampColor.ToModel(),
                Smooth = (ModulatableValueModel<float>)Smooth.ToModel(),
                Center = (ModulatableValueModel<float>)Center.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (TriColorModel)model;
            LoadBaseModel(m);
            Smooth.FromModel(m.Smooth);
            Center.FromModel(m.Center);
            ColorA.FromModel(m.ColorA);
            ColorB.FromModel(m.ColorB);
            ColorC.FromModel(m.ColorC);
            SingleChannel.FromModel(m.SingleChannel);
            ClampColor.FromModel(m.ClampColor);
        }
    }
}
