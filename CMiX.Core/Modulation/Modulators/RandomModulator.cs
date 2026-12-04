// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;

namespace CMiX.Core.Modulation.Modulators
{
    public class RandomModulator : ModulatorBase
    {
        public RandomModulator(PrefabService prefabService,
                               GenericValue<float> center,
                               GenericValue<float> width,
                               GenericValue<int> seed)
            : base(prefabService)
        {
            Center = center;
            Width = width;
            Seed = seed;
        }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[] {
            new ModulatorOutput<float>("Value"),
        };

        public GenericValue<float> Center { get; set; }
        public GenericValue<float> Width { get; set; }
        public GenericValue<int> Seed { get; set; }

        public override IControlModel ToModel()
        {
            var model = new RandomModulatorModel
            {
                Center = (GenericValueModel<float>)Center.ToModel(),
                Width = (GenericValueModel<float>)Width.ToModel(),
                Seed = (GenericValueModel<int>)Seed.ToModel(),
            };
            PopulateBaseModel(model);
            return model;
        }

        public override void FromModel(IControlModel model)
        {
            var m = (RandomModulatorModel)model;
            LoadBaseModel(m);
            Center.FromModel(m.Center);
            Width.FromModel(m.Width);
            Seed.FromModel(m.Seed);
        }
    }
}
