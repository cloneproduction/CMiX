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
    public class Muffy : TextureFilterBase
    {
        public Muffy(PrefabService prefabService,
                     ModulatableValue<float> amount,
                     ModulatableVector2 frequency,
                     ModulatableVector2 phase,
                     Blend blend,
                     Transform2D transform2D,
                     GenericValue<SampleMode> sampleMode,
                     SamplerState samplerState,
                     ModulatorHost modulators)
            : base(prefabService, blend, transform2D, sampleMode, samplerState, modulators)
        {
            Frequency = frequency;
            Phase = phase;
            Bindables = new List<ModulatableValue<float>> { amount, frequency.X, frequency.Y, phase.X, phase.Y };
            Amount.Labeled(nameof(Amount));
            Frequency.Labeled(nameof(Frequency));
            Phase.Labeled(nameof(Phase));
        }

        public ModulatableValue<float> Amount => Bindables[0];
        public ModulatableVector2 Frequency { get; }
        public ModulatableVector2 Phase { get; }

        public override IControlModel ToModel()
        {
            var model = new MuffyModel
            {
                Amount = (ModulatableValueModel<float>)Amount.ToModel(),
                Frequency = (ModulatableVector2Model)Frequency.ToModel(),
                Phase = (ModulatableVector2Model)Phase.ToModel()
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (MuffyModel)model;
            LoadBaseModel(m);
            Amount.FromModel(m.Amount);
            Frequency.FromModel(m.Frequency);
            Phase.FromModel(m.Phase);
        }
    }
}
