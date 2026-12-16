// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Texturing.Filters
{
    public record ColorEncoderLUTZModel : TextureFilterModel
    {
        public AssetSelectorModel LutFile { get; set; } = new();
    }
}
