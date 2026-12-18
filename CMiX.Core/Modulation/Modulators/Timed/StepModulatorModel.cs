// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Tempo;

namespace CMiX.Core.Modulation.Modulators
{
    public record StepModulatorModel : TimedModulatorModelBase
    {
        public GenericValueModel<StepPattern> Steps { get; set; } = new(StepPatternPresets.All.Single(preset => preset.Name == "Ramp up").Pattern);
        public GenericValueModel<int> StepCount { get; set; } = new(16);
        public GenericValueModel<StepDirection> Direction { get; set; } = new(StepDirection.Forward);
        public GenericValueModel<bool> Bipolar { get; set; } = new(false);
        public TimingModel Timing { get; set; } = new();
    }
}
