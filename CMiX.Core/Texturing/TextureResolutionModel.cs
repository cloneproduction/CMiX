// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Texturing;

public record TextureResolutionModel : IControlModel
{
    public Integer2Model Resolution { get; set; } = new(1024, 1024);
    public GenericValueModel<bool> UseCompositionResolution { get; set; } = new(false);
}
