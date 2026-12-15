// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Texturing.Sources
{
    public record TexCoordModel : TextureSourceShaderModel
    {
        public TexCoordModel()
        {
            TextureResolution = new() { Resolution = new(512, 512) };
        }
    }
}
