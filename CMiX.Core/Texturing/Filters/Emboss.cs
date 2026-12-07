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
    [FilterCategory(FilterCategory.Rendering)]
    public partial class Emboss : TextureFilterBase
    {
        public Emboss(PrefabService prefabService,
                      PrefabManager heightMapSelector,
                      GenericValue<TextureSpace> heightSpace,
                      GenericValue<Read> heightRead,
                      ModulatableValue<float> amount,
                      ModulatableValue<float> colored,
                      ModulatableVector3 direction,
                      ModulatableValue<float> radius,
                      ModulatableValue<float> mip,
                      ModulatableValue<float> sharpness,
                      Blend blend,
                      Transform2D transform2D,
                      GenericValue<SampleMode> sampleMode,
                      SamplerState samplerState,
                      ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            HeightMapSelector = heightMapSelector;
            HeightSpace = heightSpace;
            HeightRead = heightRead;
            Direction = direction;
            Bindables = new List<ModulatableValue<float>> { amount, colored, radius, mip, sharpness };
            RefuseLoops();
        }

        // The height map, Input 2 of the node. The input gives the height when it is empty.
        public PrefabManager HeightMapSelector { get; set; }
        public override IEnumerable<PrefabManager> TextureSelectors => new[] { HeightMapSelector };

        public override Guid CompositionID
        {
            get => base.CompositionID;
            set
            {
                base.CompositionID = value;
                HeightMapSelector.CompositionID = value;
            }
        }

        public GenericValue<TextureSpace> HeightSpace { get; set; }
        public GenericValue<Read> HeightRead { get; set; }
        public ModulatableValue<float> Amount => Bindables[0];
        public ModulatableValue<float> Colored => Bindables[1];
        public ModulatableVector3 Direction { get; }
        public ModulatableValue<float> Radius => Bindables[2];
        public ModulatableValue<float> Mip => Bindables[3];
        public ModulatableValue<float> Sharpness => Bindables[4];

        [ObservableProperty]
        private bool heightIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new EmbossModel
            {
                HeightMapSelector = (PrefabManagerModel)HeightMapSelector.ToModel(),
                HeightSpace = (GenericValueModel<TextureSpace>)HeightSpace.ToModel(),
                HeightRead = (GenericValueModel<Read>)HeightRead.ToModel(),
                Amount = (ModulatableValueModel<float>)Amount.ToModel(),
                Colored = (ModulatableValueModel<float>)Colored.ToModel(),
                Direction = (ModulatableVector3Model)Direction.ToModel(),
                Radius = (ModulatableValueModel<float>)Radius.ToModel(),
                Mip = (ModulatableValueModel<float>)Mip.ToModel(),
                Sharpness = (ModulatableValueModel<float>)Sharpness.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (EmbossModel)model;
            LoadBaseModel(m);
            HeightSpace.FromModel(m.HeightSpace);
            HeightRead.FromModel(m.HeightRead);
            Amount.FromModel(m.Amount);
            Colored.FromModel(m.Colored);
            Direction.FromModel(m.Direction);
            Radius.FromModel(m.Radius);
            Mip.FromModel(m.Mip);
            Sharpness.FromModel(m.Sharpness);

            HeightMapSelector.LoadFrom(m.HeightMapSelector);
        }

        // The selector holds the height map that this filter reads, so Dispose releases it.
        public override void Dispose()
        {
            base.Dispose();
            HeightMapSelector.Dispose();
        }
    }
}
