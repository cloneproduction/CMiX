// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;

namespace CMiX.Core.Modulation.Modulators
{
    // One Redis address of the project as an int output.
    public class RedisIntModulator : RedisModulatorBase<int>
    {
        public RedisIntModulator(PartFactory parts, RedisAddressRegistry registry)
            : base(parts, registry)
        {
        }
    }
}
