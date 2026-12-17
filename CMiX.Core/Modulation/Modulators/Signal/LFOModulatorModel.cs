// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Prefabs;
using CMiX.Core.Tempo;

namespace CMiX.Core.Modulation.Modulators
{
    public record LFOModulatorModel : ItemModel
    {
        public EasingModel Easing { get; set; } = new();
        public QuantizeModel Quantize { get; set; } = new();
        public GenericValueModel<int> BeatIndex { get; set; } = new(0);
        public BeatStepsModel BeatSteps { get; set; } = new();

        public GenericValueModel<float> Center { get; set; } = new(0.0f);
        public GenericValueModel<float> Width { get; set; } = new(1.0f);

        public TimingModel Timing { get; set; } = new();
        public GenericValueModel<WaveType> WaveType { get; set; } = new(Modulators.WaveType.Triangle);
        public GenericValueModel<float> Phase { get; set; } = new(0.0f);
    }
}
