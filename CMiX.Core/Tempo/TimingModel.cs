// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Tempo;

public record TimingModel : IControlModel
{
    public GenericValueModel<Timebase> Timebase { get; set; } = new(Tempo.Timebase.Beats);
    public GenericValueModel<float> Seconds { get; set; } = new(1.0f);
}
