// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;

namespace CMiX.Core.Modulation.Modulators
{
    // A modulator that gives the position and the count of a tracking source. Each value has a range.
    [ModulatorCategory(ModulatorCategory.External)]
    public abstract class TrackingModulatorBase : ModulatorBase
    {
        protected TrackingModulatorBase(PrefabService prefabService,
                                        GenericValue<int> count,
                                        GenericValue<float> x,
                                        GenericValue<float> y,
                                        FloatRange xRange,
                                        FloatRange yRange)
            : base(prefabService)
        {
            Count = count;
            X = x;
            Y = y;
            XRange = xRange;
            YRange = yRange;
        }

        public override IReadOnlyList<IModulatorOutput> Outputs { get; } = new IModulatorOutput[]
        {
            new ModulatorOutput<int>("Count"),
            new ModulatorOutput<float>("X"),
            new ModulatorOutput<float>("Y")
        };

        public GenericValue<int> Count { get; set; }
        public GenericValue<float> X { get; set; }
        public GenericValue<float> Y { get; set; }
        public FloatRange XRange { get; set; }
        public FloatRange YRange { get; set; }
    }
}
