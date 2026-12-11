// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;

namespace CMiX.Core.Modulation.Modulators
{
    // A Redis modulator with one output of type T.
    public abstract class RedisModulatorBase<T> : RedisModulatorBase
    {
        protected RedisModulatorBase(PartFactory parts, RedisAddressRegistry registry)
            : base(parts, registry)
        {
        }

        protected override IModulatorOutput Output =>
            new AddressedOutput<T>(OutputName, SelectedAddress?.Value ?? OutputName);
    }
}
