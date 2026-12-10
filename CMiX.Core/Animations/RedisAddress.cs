// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Persistence;

namespace CMiX.Core.Animations
{
    // One Redis address of the list. A Redis modulator selects one of them.
    public class RedisAddress : GenericValue<string>
    {
        public RedisAddress(IValueSync sync, ControlRegistry registry)
            : base(sync, registry)
        {
        }

        public override IControlModel ToModel() => ModelMapper.Save(this);

        public override void FromModel(IControlModel model) => ModelMapper.Load(this, model);
    }
}
