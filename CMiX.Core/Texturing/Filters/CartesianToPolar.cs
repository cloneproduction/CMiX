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
    public partial class CartesianToPolar : TextureFilterBase
    {
        public CartesianToPolar(PrefabService prefabService,
                                ModulatableVector2 center,
                                ModulatableValue<float> amount,
                                ModulatableValue<float> radius,
                                ModulatableValue<float> repeats,
                                ModulatableValue<float> squeeze,
                                ModulatableValue<float> zoom,
                                ModulatableValue<float> lens,
                                ModulatableValue<float> twirl,
                                ModulatableVector2 phase,
                                Blend blend,
                                Transform2D transform2D,
                                GenericValue<SampleMode> sampleMode,
                                SamplerState samplerState,
                                ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Center = center;
            Phase = phase;
            Bindables = new List<ModulatableValue<float>>
            {
                amount, radius, repeats, squeeze, zoom, lens, twirl,
                center.X, center.Y, phase.X, phase.Y
            };
            Center.Labeled(nameof(Center));
            Amount.Labeled(nameof(Amount));
            Radius.Labeled(nameof(Radius));
            Repeats.Labeled(nameof(Repeats));
            Squeeze.Labeled(nameof(Squeeze));
            Zoom.Labeled(nameof(Zoom));
            Lens.Labeled(nameof(Lens));
            Twirl.Labeled(nameof(Twirl));
            Phase.Labeled(nameof(Phase));
        }

        public ModulatableVector2 Center { get; }
        public ModulatableValue<float> Amount => Bindables[0];
        public ModulatableValue<float> Radius => Bindables[1];
        public ModulatableValue<float> Repeats => Bindables[2];
        public ModulatableValue<float> Squeeze => Bindables[3];
        public ModulatableValue<float> Zoom => Bindables[4];
        public ModulatableValue<float> Lens => Bindables[5];
        public ModulatableValue<float> Twirl => Bindables[6];
        public ModulatableVector2 Phase { get; }

        [ObservableProperty]
        private bool distanceIsExpanded;

        [ObservableProperty]
        private bool motionIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new CartesianToPolarModel
            {
                Center = (ModulatableVector2Model)Center.ToModel(),
                Amount = (ModulatableValueModel<float>)Amount.ToModel(),
                Radius = (ModulatableValueModel<float>)Radius.ToModel(),
                Repeats = (ModulatableValueModel<float>)Repeats.ToModel(),
                Squeeze = (ModulatableValueModel<float>)Squeeze.ToModel(),
                Zoom = (ModulatableValueModel<float>)Zoom.ToModel(),
                Lens = (ModulatableValueModel<float>)Lens.ToModel(),
                Twirl = (ModulatableValueModel<float>)Twirl.ToModel(),
                Phase = (ModulatableVector2Model)Phase.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (CartesianToPolarModel)model;
            LoadBaseModel(m);
            Center.FromModel(m.Center);
            Amount.FromModel(m.Amount);
            Radius.FromModel(m.Radius);
            Repeats.FromModel(m.Repeats);
            Squeeze.FromModel(m.Squeeze);
            Zoom.FromModel(m.Zoom);
            Lens.FromModel(m.Lens);
            Twirl.FromModel(m.Twirl);
            Phase.FromModel(m.Phase);
        }
    }
}
