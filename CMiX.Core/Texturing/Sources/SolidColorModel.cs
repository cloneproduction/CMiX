// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Texturing.Sources
{
    public record SolidColorModel : TextureSourceShaderModel
    {
        public SolidColorModel()
        {
            TextureResolution = new() { Resolution = new(512, 512) };
        }

        public GenericValueModel<string> Color { get; set; } = new("#FFFFFFFF");
    }
}
