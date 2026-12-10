// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Persistence;

namespace CMiX.Core.Animations
{
    // One value of the list of a BeatStepModulator.
    public class BeatStep : GenericValue<float>
    {
        public BeatStep(IValueSync sync, ControlRegistry registry)
            : base(sync, registry)
        {
        }

        public override IControlModel ToModel() => ModelMapper.Save(this);

        public override void FromModel(IControlModel model) => ModelMapper.Load(this, model);
    }
}
