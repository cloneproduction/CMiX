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
    [FilterCategory(FilterCategory.Rendering)]
    public class Frost : TextureFilterBase
    {
        public Frost(PrefabService prefabService,
                     PrefabManager noiseMapSelector,
                     ModulatableVector2 radius,
                     GenericValue<int> seed,
                     ModulatableValue<float> frequency,
                     Blend blend,
                     Transform2D transform2D,
                     GenericValue<SampleMode> sampleMode,
                     SamplerState samplerState,
                     ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            NoiseMapSelector = noiseMapSelector;
            Radius = radius;
            Seed = seed;
            Bindables = new List<ModulatableValue<float>> { frequency };
            RefuseLoops();
        }

        // The noise map, Input 2 of the node. A hash of the composition texel gives the random number when it is empty.
        public PrefabManager NoiseMapSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { NoiseMapSelector };

        public override Guid CompositionID
        {
            get => base.CompositionID;
            set
            {
                base.CompositionID = value;
                NoiseMapSelector.CompositionID = value;
            }
        }

        public ModulatableVector2 Radius { get; }
        public GenericValue<int> Seed { get; set; }
        public ModulatableValue<float> Frequency => Bindables[0];

        public override IControlModel ToModel()
        {
            var model = new FrostModel
            {
                NoiseMapSelector = (PrefabManagerModel)NoiseMapSelector.ToModel(),
                Radius = (ModulatableVector2Model)Radius.ToModel(),
                Seed = (GenericValueModel<int>)Seed.ToModel(),
                Frequency = (ModulatableValueModel<float>)Frequency.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (FrostModel)model;
            LoadBaseModel(m);
            Radius.FromModel(m.Radius);
            Seed.FromModel(m.Seed);
            Frequency.FromModel(m.Frequency);

            NoiseMapSelector.LoadFrom(m.NoiseMapSelector);
        }

        // The selector holds the noise map that this filter reads, so Dispose releases it.
        public override void Dispose()
        {
            base.Dispose();
            NoiseMapSelector.Dispose();
        }
    }
}
