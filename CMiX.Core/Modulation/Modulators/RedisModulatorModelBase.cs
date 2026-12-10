// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;

namespace CMiX.Core.Modulation.Modulators
{
    // The model part that the Redis modulators share. The JSON keys are fixed.
    public abstract record RedisModulatorModelBase : ItemModel
    {
        public GenericValueModel<Guid?> SelectedAddressID { get; set; } = new(null);
    }
}
