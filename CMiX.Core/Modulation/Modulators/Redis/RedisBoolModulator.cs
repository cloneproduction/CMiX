// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;

namespace CMiX.Core.Modulation.Modulators
{
    // One Redis address of the project as a bool output.
    public class RedisBoolModulator : RedisModulatorBase<bool>
    {
        public RedisBoolModulator(PartFactory parts, RedisAddressRegistry registry)
            : base(parts, registry)
        {
        }
    }
}
