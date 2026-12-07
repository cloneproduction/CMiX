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
    public class BackgroundSubtraction : TextureFilterBase
    {
        public BackgroundSubtraction(PrefabService prefabService,
                                     PrefabManager backgroundSelector,
                                     GenericValue<TextureSpace> backgroundSpace,
                                     ModulatableValue<float> threshold,
                                     ModulatableValue<float> softness,
                                     ModulatableValue<float> invert,
                                     Blend blend,
                                     Transform2D transform2D,
                                     GenericValue<SampleMode> sampleMode,
                                     SamplerState samplerState,
                                     ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            BackgroundSelector = backgroundSelector;
            BackgroundSpace = backgroundSpace;
            Bindables = new List<ModulatableValue<float>> { threshold, softness, invert };
            RefuseLoops();
        }

        // The empty scene, Input 2 of the node.
        public PrefabManager BackgroundSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { BackgroundSelector };

        public override Guid CompositionID
        {
            get => base.CompositionID;
            set
            {
                base.CompositionID = value;
                BackgroundSelector.CompositionID = value;
            }
        }

        public GenericValue<TextureSpace> BackgroundSpace { get; set; }
        public ModulatableValue<float> Threshold => Bindables[0];
        public ModulatableValue<float> Softness => Bindables[1];
        public ModulatableValue<float> Invert => Bindables[2];

        public override IControlModel ToModel()
        {
            var model = new BackgroundSubtractionModel
            {
                BackgroundSelector = (PrefabManagerModel)BackgroundSelector.ToModel(),
                BackgroundSpace = (GenericValueModel<TextureSpace>)BackgroundSpace.ToModel(),
                Threshold = (ModulatableValueModel<float>)Threshold.ToModel(),
                Softness = (ModulatableValueModel<float>)Softness.ToModel(),
                Invert = (ModulatableValueModel<float>)Invert.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (BackgroundSubtractionModel)model;
            LoadBaseModel(m);
            BackgroundSpace.FromModel(m.BackgroundSpace);
            Threshold.FromModel(m.Threshold);
            Softness.FromModel(m.Softness);
            Invert.FromModel(m.Invert);

            BackgroundSelector.LoadFrom(m.BackgroundSelector);
        }

        // The selector holds the background that this filter compares with, so Dispose releases it.
        public override void Dispose()
        {
            base.Dispose();
            BackgroundSelector.Dispose();
        }
    }
}
