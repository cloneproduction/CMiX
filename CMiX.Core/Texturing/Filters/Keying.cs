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
    [FilterCategory(FilterCategory.Color)]
    public partial class Keying : TextureFilterBase
    {
        public Keying(PrefabService prefabService,
                      GenericValue<string> keyColor,
                      ModulatableValue<float> lumaWeight,
                      ModulatableValue<float> low,
                      ModulatableValue<float> high,
                      ModulatableValue<float> softness,
                      ModulatableValue<float> invert,
                      ModulatableValue<float> despill,
                      Blend blend,
                      Transform2D transform2D,
                      GenericValue<SampleMode> sampleMode,
                      SamplerState samplerState,
                      ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            KeyColor = keyColor;
            Bindables = new List<ModulatableValue<float>> { lumaWeight, low, high, softness, invert, despill };
            Colors = new() { KeyColor.Labeled(nameof(KeyColor)) };
            LumaWeight.Labeled(nameof(LumaWeight));
            Low.Labeled(nameof(Low));
            High.Labeled(nameof(High));
            Softness.Labeled(nameof(Softness));
            Invert.Labeled(nameof(Invert));
            Despill.Labeled(nameof(Despill));
        }

        public GenericValue<string> KeyColor { get; set; }
        public ModulatableValue<float> LumaWeight => Bindables[0];
        public ModulatableValue<float> Low => Bindables[1];
        public ModulatableValue<float> High => Bindables[2];
        public ModulatableValue<float> Softness => Bindables[3];
        public ModulatableValue<float> Invert => Bindables[4];
        public ModulatableValue<float> Despill => Bindables[5];

        [ObservableProperty]
        private bool matteIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new KeyingModel
            {
                KeyColor = (GenericValueModel<string>)KeyColor.ToModel(),
                LumaWeight = (ModulatableValueModel<float>)LumaWeight.ToModel(),
                Low = (ModulatableValueModel<float>)Low.ToModel(),
                High = (ModulatableValueModel<float>)High.ToModel(),
                Softness = (ModulatableValueModel<float>)Softness.ToModel(),
                Invert = (ModulatableValueModel<float>)Invert.ToModel(),
                Despill = (ModulatableValueModel<float>)Despill.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (KeyingModel)model;
            LoadBaseModel(m);
            KeyColor.FromModel(m.KeyColor);
            LumaWeight.FromModel(m.LumaWeight);
            Low.FromModel(m.Low);
            High.FromModel(m.High);
            Softness.FromModel(m.Softness);
            Invert.FromModel(m.Invert);
            Despill.FromModel(m.Despill);
        }
    }
}
