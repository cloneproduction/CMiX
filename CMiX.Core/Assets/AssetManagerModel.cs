// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation;

namespace CMiX.Core.Assets;

public record AssetManagerModel : IControlModel
{
    public List<string> AssetPaths { get; set; } = [];
}
