// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Assets
{
    // The kind of asset a file extension resolves to. Kept separate from any concrete asset or
    // texture source type, because AssetManager and AssetSelector construct IAsset instances while
    // TextureDropBehavior constructs texture source instances from the same extension list.
    public enum AssetKind
    {
        Image,
        Geometry,
        Video
    }
}
