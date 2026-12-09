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
    [FilterCategory(FilterCategory.Stylize)]
    public partial class Droste : TextureFilterBase
    {
        public Droste(PrefabService prefabService,
                      ModulatableVector2 center,
                      ModulatableValue<float> amount,
                      ModulatableValue<float> scale,
                      ModulatableValue<float> strands,
                      ModulatableValue<float> periodicity,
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
            Bindables = new List<ModulatableValue<float>> { amount, scale, strands, periodicity, center.X, center.Y, phase.X, phase.Y };
            Center.Labeled(nameof(Center));
            Amount.Labeled(nameof(Amount));
            Scale.Labeled(nameof(Scale));
            Strands.Labeled(nameof(Strands));
            Periodicity.Labeled(nameof(Periodicity));
            Phase.Labeled(nameof(Phase));
        }

        public ModulatableVector2 Center { get; }
        public ModulatableValue<float> Amount => Bindables[0];
        public ModulatableValue<float> Scale => Bindables[1];
        public ModulatableValue<float> Strands => Bindables[2];
        public ModulatableValue<float> Periodicity => Bindables[3];
        public ModulatableVector2 Phase { get; }

        [ObservableProperty]
        private bool spiralIsExpanded;

        public override IControlModel ToModel()
        {
            var model = new DrosteModel
            {
                Center = (ModulatableVector2Model)Center.ToModel(),
                Amount = (ModulatableValueModel<float>)Amount.ToModel(),
                Scale = (ModulatableValueModel<float>)Scale.ToModel(),
                Strands = (ModulatableValueModel<float>)Strands.ToModel(),
                Periodicity = (ModulatableValueModel<float>)Periodicity.ToModel(),
                Phase = (ModulatableVector2Model)Phase.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (DrosteModel)model;
            LoadBaseModel(m);
            Center.FromModel(m.Center);
            Amount.FromModel(m.Amount);
            Scale.FromModel(m.Scale);
            Strands.FromModel(m.Strands);
            Periodicity.FromModel(m.Periodicity);
            Phase.FromModel(m.Phase);
        }
    }
}
