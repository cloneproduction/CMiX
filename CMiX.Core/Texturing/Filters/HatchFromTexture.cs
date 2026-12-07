// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Blend)]
    public class HatchFromTexture : TextureFilterBase
    {
        public HatchFromTexture(PrefabService prefabService,
                                PrefabManager hatchSelector,
                                GenericValue<string> color,
                                ModulatableValue<float> brightness,
                                ModulatableValue<float> size,
                                ModulatableValue<float> amount,
                                Blend blend,
                                Transform2D transform2D,
                                GenericValue<SampleMode> sampleMode,
                                SamplerState samplerState,
                                ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            HatchSelector = hatchSelector;
            Color = color;
            Bindables = new List<ModulatableValue<float>> { brightness, size, amount };
            RefuseLoops();
        }

        // The strokes of the dark, the middle and the light tones, Input 2 of the node.
        public PrefabManager HatchSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { HatchSelector };

        public override Guid CompositionID
        {
            get => base.CompositionID;
            set
            {
                base.CompositionID = value;
                HatchSelector.CompositionID = value;
            }
        }

        public GenericValue<string> Color { get; set; }
        public ModulatableValue<float> Brightness => Bindables[0];
        public ModulatableValue<float> Size => Bindables[1];
        public ModulatableValue<float> Amount => Bindables[2];

        public override IControlModel ToModel()
        {
            var model = new HatchFromTextureModel
            {
                HatchSelector = (PrefabManagerModel)HatchSelector.ToModel(),
                Color = (GenericValueModel<string>)Color.ToModel(),
                Brightness = (ModulatableValueModel<float>)Brightness.ToModel(),
                Size = (ModulatableValueModel<float>)Size.ToModel(),
                Amount = (ModulatableValueModel<float>)Amount.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (HatchFromTextureModel)model;
            LoadBaseModel(m);
            Color.FromModel(m.Color);
            Brightness.FromModel(m.Brightness);
            Size.FromModel(m.Size);
            Amount.FromModel(m.Amount);

            HatchSelector.LoadFrom(m.HatchSelector);
        }

        // The selector holds the hatch that this filter draws with, so Dispose releases it.
        public override void Dispose()
        {
            base.Dispose();
            HatchSelector.Dispose();
        }
    }
}
