// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CMiX.Foundation;

namespace CMiX.Core.Texturing;

public record TextureModel : IControlModel
{
    public DiffuseTextureModel DiffuseTexture { get; set; } = new();
    public MaskTextureModel MaskTexture { get; set; } = new();
}
