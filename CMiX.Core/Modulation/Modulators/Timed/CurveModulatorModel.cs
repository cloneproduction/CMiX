// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Curves;
using CMiX.Core.Prefabs;
using CMiX.Core.Tempo;

namespace CMiX.Core.Modulation.Modulators
{
    public record CurveModulatorModel : BeatTimedModulatorModelBase
    {
        public GenericValueModel<Curve> Curve { get; set; } = new(CurvePresets.Time.Single(preset => preset.Name == "Triangle").Curve);
        public GenericValueModel<CurvePlayMode> Mode { get; set; } = new(CurvePlayMode.Loop);
        public TimingModel Timing { get; set; } = new();
        public ButtonModel Play { get; set; } = new();
    }
}
