// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Texturing.Sources
{
    // The members that every shader source model holds. A source model with another default size sets it in its constructor.
    public abstract record TextureSourceShaderModel : TextureShaderModel
    {
        public PrefabManagerModel TextureModifierManager { get; set; } = new();
        public TextureResolutionModel TextureResolution { get; set; } = new();
    }
}
