// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Assets;

public record AssetSelectorModel : IControlModel
{
    public GenericValueModel<string> FilePath { get; init; } = new(string.Empty);
    
}
