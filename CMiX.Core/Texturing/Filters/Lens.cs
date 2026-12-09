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
    [FilterCategory(FilterCategory.Distortion)]
    public partial class Lens : TextureFilterBase
    {
        public Lens(PrefabService prefabService,
                    ModulatableVector2 center,
                    ModulatableValue<float> radius,
                    ModulatableValue<float> softness,
                    ModulatableValue<float> twirl,
                    ModulatableVector2 magnify,
                    ModulatableValue<float> rings,
                    ModulatableValue<float> ringCount,
                    ModulatableValue<float> ringPhase,
                    Blend blend,
                    Transform2D transform2D,
                    GenericValue<SampleMode> sampleMode,
                    SamplerState samplerState,
                    ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Center = center;
            Magnify = magnify;
            Bindables = new List<ModulatableValue<float>>
            {
                radius, softness, twirl, rings, ringCount, ringPhase,
                center.X, center.Y, magnify.X, magnify.Y
            };
            Center.Labeled(nameof(Center));
            Radius.Labeled(nameof(Radius));
            Softness.Labeled(nameof(Softness));
            Twirl.Labeled(nameof(Twirl));
            Magnify.Labeled(nameof(Magnify));
            Rings.Labeled(nameof(Rings));
            RingCount.Labeled(nameof(RingCount));
            RingPhase.Labeled(nameof(RingPhase));
        }

        public ModulatableVector2 Center { get; }
        public ModulatableValue<float> Radius => Bindables[0];
        public ModulatableValue<float> Softness => Bindables[1];
        public ModulatableValue<float> Twirl => Bindables[2];
        public ModulatableVector2 Magnify { get; }
        public ModulatableValue<float> Rings => Bindables[3];
        public ModulatableValue<float> RingCount => Bindables[4];
        public ModulatableValue<float> RingPhase => Bindables[5];

        [ObservableProperty]
        private bool twirlIsExpanded;

        [ObservableProperty]
        private bool ringsIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new LensModel
            {
                Center = (ModulatableVector2Model)Center.ToModel(),
                Radius = (ModulatableValueModel<float>)Radius.ToModel(),
                Softness = (ModulatableValueModel<float>)Softness.ToModel(),
                Twirl = (ModulatableValueModel<float>)Twirl.ToModel(),
                Magnify = (ModulatableVector2Model)Magnify.ToModel(),
                Rings = (ModulatableValueModel<float>)Rings.ToModel(),
                RingCount = (ModulatableValueModel<float>)RingCount.ToModel(),
                RingPhase = (ModulatableValueModel<float>)RingPhase.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (LensModel)model;
            LoadBaseModel(m);
            Center.FromModel(m.Center);
            Radius.FromModel(m.Radius);
            Softness.FromModel(m.Softness);
            Twirl.FromModel(m.Twirl);
            Magnify.FromModel(m.Magnify);
            Rings.FromModel(m.Rings);
            RingCount.FromModel(m.RingCount);
            RingPhase.FromModel(m.RingPhase);
        }
    }
}
