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
    [FilterCategory(FilterCategory.Color)]
    public class ColorEncoderLUTZ : TextureFilterBase
    {
        public ColorEncoderLUTZ(PrefabService prefabService,
                                PrefabManager lutSelector,
                                ModulatableValue<float> size,
                                Blend blend,
                                Transform2D transform2D,
                                GenericValue<SampleMode> sampleMode,
                                SamplerState samplerState,
                                ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            LutSelector = lutSelector;
            Bindables = new List<ModulatableValue<float>> { size };
            RefuseLoops();
        }

        // The lookup table, Input 2 of the node.
        public PrefabManager LutSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { LutSelector };

        public override Guid CompositionID
        {
            get => base.CompositionID;
            set
            {
                base.CompositionID = value;
                LutSelector.CompositionID = value;
            }
        }

        public ModulatableValue<float> Size => Bindables[0];

        public override IControlModel ToModel()
        {
            var model = new ColorEncoderLUTZModel
            {
                LutSelector = (PrefabManagerModel)LutSelector.ToModel(),
                Size = (ModulatableValueModel<float>)Size.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (ColorEncoderLUTZModel)model;
            LoadBaseModel(m);
            Size.FromModel(m.Size);

            LutSelector.LoadFrom(m.LutSelector);
        }

        // The selector holds the table that this filter reads, so Dispose releases it.
        public override void Dispose()
        {
            base.Dispose();
            LutSelector.Dispose();
        }
    }
}
