// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Modulation.Modulators
{
    // One Redis address of the project as a bool output.
    public class RedisBoolModulator : RedisModulatorBase<bool>
    {
        public RedisBoolModulator(RedisAddressRegistry registry,
                                  GenericValue<Guid?> selectedAddressID)
            : base(registry, selectedAddressID)
        {
        }
    }
}
