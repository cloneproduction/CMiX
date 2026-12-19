// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Tempo;

public record QuantizeModel : IControlModel
{
    public GenericValueModel<bool> IsEnabled { get; set; } = new(false);
    public GenericValueModel<int> Steps { get; set; } = new(4);
}
