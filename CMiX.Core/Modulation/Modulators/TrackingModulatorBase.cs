// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Modulation.Modulators
{
    // A modulator that gives the position and the count of a tracking source. Each value has a range.
    [ModulatorCategory(ModulatorCategory.External)]
    public abstract class TrackingModulatorBase : ModulatorBase
    {
        protected TrackingModulatorBase(PartFactory parts)
        {
            Count = parts.Value<int>();
            X = parts.Value<float>();
            Y = parts.Value<float>();
            XRange = parts.Make<FloatRange>();
            YRange = parts.Make<FloatRange>();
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
