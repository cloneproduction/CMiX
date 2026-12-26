// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Texturing.Sources;

public record VideoInModel : TextureSourceModel
{
    public GenericValueModel<int> SizeX { get; set; } = new(1920);
    public GenericValueModel<int> SizeY { get; set; } = new(1080);
}
