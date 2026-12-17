// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Curves;
using CMiX.Core.Prefabs;
using CMiX.Core.Tempo;

namespace CMiX.Core.Modulation.Modulators
{
    public record CurveModulatorModel : ItemModel
    {
        public EasingModel Easing { get; set; } = new();
        public GenericValueModel<int> BeatIndex { get; set; } = new(0);
        public BeatStepsModel BeatSteps { get; set; } = new();

        public GenericValueModel<float> Center { get; set; } = new(0.0f);
        public GenericValueModel<float> Width { get; set; } = new(1.0f);

        public GenericValueModel<Curve> Curve { get; set; } = new(CurvePresets.Time.Single(preset => preset.Name == "Triangle").Curve);
        public GenericValueModel<CurvePlayMode> Mode { get; set; } = new(CurvePlayMode.Loop);
        public GenericValueModel<Timebase> Timebase { get; set; } = new(Modulators.Timebase.Beats);
        public GenericValueModel<float> Seconds { get; set; } = new(1.0f);
        public ButtonModel Play { get; set; } = new();
    }
}
