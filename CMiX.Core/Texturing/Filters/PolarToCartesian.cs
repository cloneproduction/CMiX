// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs;
using CMiX.Core.Transformation;
using CMiX.Shaders;

namespace CMiX.Core.Texturing.Filters
{
    [FilterCategory(FilterCategory.Distortion)]
    public class PolarToCartesian : TextureFilterBase
    {
        public PolarToCartesian(PrefabService prefabService,
                                ModulatableVector2 center,
                                ModulatableValue<float> amount,
                                ModulatableValue<float> radius,
                                ModulatableValue<float> angle,
                                Blend blend,
                                Transform2D transform2D,
                                GenericValue<SampleMode> sampleMode,
                                SamplerState samplerState,
                                ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Center = center;
            Bindables = new List<ModulatableValue<float>>
            {
                amount, radius, angle, center.X, center.Y
            };
            Center.Labeled(nameof(Center));
            Amount.Labeled(nameof(Amount));
            Radius.Labeled(nameof(Radius));
            Angle.Labeled(nameof(Angle));
        }

        public ModulatableVector2 Center { get; }
        public ModulatableValue<float> Amount => Bindables[0];
        public ModulatableValue<float> Radius => Bindables[1];
        public ModulatableValue<float> Angle => Bindables[2];

        public override IControlModel ToModel()
        {
            var model = new PolarToCartesianModel
            {
                Center = (ModulatableVector2Model)Center.ToModel(),
                Amount = (ModulatableValueModel<float>)Amount.ToModel(),
                Radius = (ModulatableValueModel<float>)Radius.ToModel(),
                Angle = (ModulatableValueModel<float>)Angle.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (PolarToCartesianModel)model;
            LoadBaseModel(m);
            Center.FromModel(m.Center);
            Amount.FromModel(m.Amount);
            Radius.FromModel(m.Radius);
            Angle.FromModel(m.Angle);
        }
    }
}
