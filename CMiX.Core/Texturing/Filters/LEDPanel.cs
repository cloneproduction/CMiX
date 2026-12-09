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
    public partial class LEDPanel : TextureFilterBase
    {
        public LEDPanel(PrefabService prefabService,
                        ModulatableValue<float> size,
                        ModulatableValue<float> stagger,
                        ModulatableValue<float> maskBorder,
                        ModulatableValue<float> maskIntensity,
                        Blend blend,
                        Transform2D transform2D,
                        GenericValue<SampleMode> sampleMode,
                        SamplerState samplerState,
                        ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Bindables = new List<ModulatableValue<float>> { size, stagger, maskBorder, maskIntensity };
            Size.Labeled(nameof(Size));
            Stagger.Labeled(nameof(Stagger));
            MaskBorder.Labeled(nameof(MaskBorder));
            MaskIntensity.Labeled(nameof(MaskIntensity));
        }

        public ModulatableValue<float> Size => Bindables[0];
        public ModulatableValue<float> Stagger => Bindables[1];
        public ModulatableValue<float> MaskBorder => Bindables[2];
        public ModulatableValue<float> MaskIntensity => Bindables[3];

        [ObservableProperty]
        private bool maskIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new LEDPanelModel
            {
                Size = (ModulatableValueModel<float>)Size.ToModel(),
                Stagger = (ModulatableValueModel<float>)Stagger.ToModel(),
                MaskBorder = (ModulatableValueModel<float>)MaskBorder.ToModel(),
                MaskIntensity = (ModulatableValueModel<float>)MaskIntensity.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (LEDPanelModel)model;
            LoadBaseModel(m);
            Size.FromModel(m.Size);
            Stagger.FromModel(m.Stagger);
            MaskBorder.FromModel(m.MaskBorder);
            MaskIntensity.FromModel(m.MaskIntensity);
        }
    }
}
