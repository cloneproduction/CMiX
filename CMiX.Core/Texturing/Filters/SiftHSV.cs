// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Shaders;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Color)]
    public partial class SiftHSV : TextureFilterBase
    {
        public SiftHSV(PrefabService prefabService,
                       PrefabManager matchTextureSelector,
                       PrefabManager otherTextureSelector,
                       GenericValue<string> keyColor,
                       ModulatableValue<float> hueRange,
                       ModulatableValue<float> saturationRange,
                       ModulatableValue<float> valueRange,
                       GenericValue<string> matchColor,
                       GenericValue<string> otherColor,
                       GenericValue<TextureSpace> matchSpace,
                       GenericValue<TextureSpace> otherSpace,
                       ModulatableValue<float> matchAmount,
                       ModulatableValue<float> otherAmount,
                       Blend blend,
                       Transform2D transform2D,
                       GenericValue<SampleMode> sampleMode,
                       SamplerState samplerState,
                       ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            MatchTextureSelector = matchTextureSelector;
            OtherTextureSelector = otherTextureSelector;
            KeyColor = keyColor;
            MatchColor = matchColor;
            OtherColor = otherColor;
            MatchSpace = matchSpace;
            OtherSpace = otherSpace;
            Bindables = new List<ModulatableValue<float>> { hueRange, saturationRange, valueRange, matchAmount, otherAmount };
            RefuseLoops();
        }

        // The texture of the matching pixels, Input 2 of the node.
        public PrefabManager MatchTextureSelector { get; set; }

        // The texture of the other pixels, Input 3 of the node.
        public PrefabManager OtherTextureSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { MatchTextureSelector, OtherTextureSelector };

        public override Guid CompositionID
        {
            get => base.CompositionID;
            set
            {
                base.CompositionID = value;
                MatchTextureSelector.CompositionID = value;
                OtherTextureSelector.CompositionID = value;
            }
        }

        public GenericValue<string> KeyColor { get; set; }
        public GenericValue<string> MatchColor { get; set; }
        public GenericValue<string> OtherColor { get; set; }
        public GenericValue<TextureSpace> MatchSpace { get; set; }
        public GenericValue<TextureSpace> OtherSpace { get; set; }
        public ModulatableValue<float> HueRange => Bindables[0];
        public ModulatableValue<float> SaturationRange => Bindables[1];
        public ModulatableValue<float> ValueRange => Bindables[2];
        public ModulatableValue<float> MatchAmount => Bindables[3];
        public ModulatableValue<float> OtherAmount => Bindables[4];

        [ObservableProperty]
        private bool replaceIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new SiftHSVModel
            {
                MatchTextureSelector = (PrefabManagerModel)MatchTextureSelector.ToModel(),
                OtherTextureSelector = (PrefabManagerModel)OtherTextureSelector.ToModel(),
                KeyColor = (GenericValueModel<string>)KeyColor.ToModel(),
                HueRange = (ModulatableValueModel<float>)HueRange.ToModel(),
                SaturationRange = (ModulatableValueModel<float>)SaturationRange.ToModel(),
                ValueRange = (ModulatableValueModel<float>)ValueRange.ToModel(),
                MatchColor = (GenericValueModel<string>)MatchColor.ToModel(),
                OtherColor = (GenericValueModel<string>)OtherColor.ToModel(),
                MatchSpace = (GenericValueModel<TextureSpace>)MatchSpace.ToModel(),
                OtherSpace = (GenericValueModel<TextureSpace>)OtherSpace.ToModel(),
                MatchAmount = (ModulatableValueModel<float>)MatchAmount.ToModel(),
                OtherAmount = (ModulatableValueModel<float>)OtherAmount.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (SiftHSVModel)model;
            LoadBaseModel(m);
            KeyColor.FromModel(m.KeyColor);
            HueRange.FromModel(m.HueRange);
            SaturationRange.FromModel(m.SaturationRange);
            ValueRange.FromModel(m.ValueRange);
            MatchColor.FromModel(m.MatchColor);
            OtherColor.FromModel(m.OtherColor);
            MatchSpace.FromModel(m.MatchSpace);
            OtherSpace.FromModel(m.OtherSpace);
            MatchAmount.FromModel(m.MatchAmount);
            OtherAmount.FromModel(m.OtherAmount);

            MatchTextureSelector.LoadFrom(m.MatchTextureSelector);
            OtherTextureSelector.LoadFrom(m.OtherTextureSelector);
        }

        // The selectors hold the textures that this filter replaces with, so Dispose releases them.
        public override void Dispose()
        {
            base.Dispose();
            MatchTextureSelector.Dispose();
            OtherTextureSelector.Dispose();
        }
    }
}
