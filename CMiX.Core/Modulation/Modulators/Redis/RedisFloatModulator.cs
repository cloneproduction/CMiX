// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Factories;

namespace CMiX.Core.Modulation.Modulators
{
    // One Redis address of the project as a float output, mapped into a range.
    public class RedisFloatModulator : RedisModulatorBase<float>
    {
        public RedisFloatModulator(PartFactory parts, RedisAddressRegistry registry)
            : base(parts, registry)
        {
            Range = parts.Make<FloatRange>();
        }

        public FloatRange Range { get; set; }
    }
}
