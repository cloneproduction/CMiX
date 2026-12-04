// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;

namespace CMiX.Core.Modulation.Modulators
{
    // The model part that the tracking modulators share. The JSON keys are fixed.
    public abstract record TrackingModulatorModelBase : IPrefabModel, IModulatorModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public GenericValueModel<int> Count { get; set; } = new(0);
        public GenericValueModel<float> X { get; set; } = new(0f);
        public GenericValueModel<float> Y { get; set; } = new(0f);
        public FloatRangeModel XRange { get; set; } = new(-1f, 1f);
        public FloatRangeModel YRange { get; set; } = new(1f, -1f);
    }
}
