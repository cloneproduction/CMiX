// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Texturing.Sources;

public record TouchBlobModel : TextureSourceModel
{
    public TextureResolutionModel TextureResolution { get; set; } = new() { Resolution = new(1024, 1024) };
    public GenericValueModel<float> Size { get; set; } = new(0.2f);
    public GenericValueModel<string> Color { get; set; } = new("#FFFFFFFF");
    public GenericValueModel<string> Background { get; set; } = new("#FF000000");
}
