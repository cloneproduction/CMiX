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
    public partial class Tunnels : TextureFilterBase
    {
        public Tunnels(PrefabService prefabService,
                       GenericValue<TunnelKind> kind,
                       ModulatableVector2 center,
                       ModulatableValue<float> amount,
                       ModulatableValue<float> angle,
                       ModulatableValue<float> distance,
                       ModulatableValue<float> phase,
                       ModulatableValue<float> offset,
                       ModulatableValue<float> fogDistance,
                       GenericValue<string> fogColor,
                       Blend blend,
                       Transform2D transform2D,
                       GenericValue<SampleMode> sampleMode,
                       SamplerState samplerState,
                       ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Kind = kind;
            Center = center;
            FogColor = fogColor;
            Bindables = new List<ModulatableValue<float>> { amount, angle, distance, phase, offset, fogDistance, center.X, center.Y };
            Integers = new() { new EnumPin<TunnelKind>(Kind.Labeled(nameof(Kind))) };
            Colors = new() { FogColor.Labeled(nameof(FogColor)) };
            Center.Labeled(nameof(Center));
            Amount.Labeled(nameof(Amount));
            Angle.Labeled(nameof(Angle));
            Distance.Labeled(nameof(Distance));
            Phase.Labeled(nameof(Phase));
            Offset.Labeled(nameof(Offset));
            FogDistance.Labeled(nameof(FogDistance));
        }

        public GenericValue<TunnelKind> Kind { get; set; }
        public ModulatableVector2 Center { get; }
        public ModulatableValue<float> Amount => Bindables[0];
        public ModulatableValue<float> Angle => Bindables[1];
        public ModulatableValue<float> Distance => Bindables[2];
        public ModulatableValue<float> Phase => Bindables[3];
        public ModulatableValue<float> Offset => Bindables[4];
        public ModulatableValue<float> FogDistance => Bindables[5];
        public GenericValue<string> FogColor { get; set; }

        [ObservableProperty]
        private bool fogIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new TunnelsModel
            {
                Kind = (GenericValueModel<TunnelKind>)Kind.ToModel(),
                Center = (ModulatableVector2Model)Center.ToModel(),
                Amount = (ModulatableValueModel<float>)Amount.ToModel(),
                Angle = (ModulatableValueModel<float>)Angle.ToModel(),
                Distance = (ModulatableValueModel<float>)Distance.ToModel(),
                Phase = (ModulatableValueModel<float>)Phase.ToModel(),
                Offset = (ModulatableValueModel<float>)Offset.ToModel(),
                FogDistance = (ModulatableValueModel<float>)FogDistance.ToModel(),
                FogColor = (GenericValueModel<string>)FogColor.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (TunnelsModel)model;
            LoadBaseModel(m);
            Kind.FromModel(m.Kind);
            Center.FromModel(m.Center);
            Amount.FromModel(m.Amount);
            Angle.FromModel(m.Angle);
            Distance.FromModel(m.Distance);
            Phase.FromModel(m.Phase);
            Offset.FromModel(m.Offset);
            FogDistance.FromModel(m.FogDistance);
            FogColor.FromModel(m.FogColor);
        }
    }
}
