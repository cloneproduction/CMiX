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
    public partial class TransformColorChannel : TextureFilterBase
    {
        public TransformColorChannel(PrefabService prefabService,
                                     GenericValue<ColorSpace> space,
                                     Transform2D transform0,
                                     Transform2D transform1,
                                     Transform2D transform2,
                                     Transform2D transform3,
                                     Blend blend,
                                     Transform2D transform2D,
                                     GenericValue<SampleMode> sampleMode,
                                     SamplerState samplerState,
                                     ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Space = space;
            Transform0 = transform0;
            Transform1 = transform1;
            Transform2 = transform2;
            Transform3 = transform3;
            Integers = new() { new EnumPin<ColorSpace>(Space.Labeled(nameof(Space))) };
        }

        public GenericValue<ColorSpace> Space { get; set; }

        // Each transform moves the read of one component of Space. Transform3 moves the alpha, or the black in CMYK.
        public Transform2D Transform0 { get; set; }
        public Transform2D Transform1 { get; set; }
        public Transform2D Transform2 { get; set; }
        public Transform2D Transform3 { get; set; }

        [ObservableProperty]
        private bool transform0IsExpanded;

        [ObservableProperty]
        private bool transform1IsExpanded;

        [ObservableProperty]
        private bool transform2IsExpanded;

        [ObservableProperty]
        private bool transform3IsExpanded;

        public override IControlModel ToModel()
        {
            var model = new TransformColorChannelModel
            {
                Space = (GenericValueModel<ColorSpace>)Space.ToModel(),
                Transform0 = (Transform2DModel)Transform0.ToModel(),
                Transform1 = (Transform2DModel)Transform1.ToModel(),
                Transform2 = (Transform2DModel)Transform2.ToModel(),
                Transform3 = (Transform2DModel)Transform3.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (TransformColorChannelModel)model;
            LoadBaseModel(m);
            Space.FromModel(m.Space);
            Transform0.FromModel(m.Transform0);
            Transform1.FromModel(m.Transform1);
            Transform2.FromModel(m.Transform2);
            Transform3.FromModel(m.Transform3);
        }
    }
}
