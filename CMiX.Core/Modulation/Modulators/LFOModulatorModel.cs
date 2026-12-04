// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Animations;
using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;

namespace CMiX.Core.Modulation.Modulators
{
    public record LFOModulatorModel : IPrefabModel, IModulatorModel
    {
        public Guid ID { get; set; } = Guid.NewGuid();
        public PrefabServiceModel PrefabService { get; set; } = new();
        public GenericValueModel<float> Period { get; set; } = new(10.0f);
        public FloatRangeModel Range { get; set; } = new(-1.0f, 1.0f);
        public GenericValueModel<WaveType> WaveType { get; set; } = new(Modulators.WaveType.Triangle);
        public QuantizeModel Quantize { get; set; } = new();
    }
}
