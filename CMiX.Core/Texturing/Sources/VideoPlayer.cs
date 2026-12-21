// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Assets;
using CMiX.Core.Modulation;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Texturing.Sources;

public class VideoPlayer : TextureSourceBase, IAssetTextureSource
{
    public VideoPlayer(PartFactory parts) : base(parts)
    {
        SeekTarget = parts.Modulatable<float>().Labeled(nameof(SeekTarget));
        Playing = parts.Modulatable<bool>().Labeled(nameof(Playing));
        DoSeek = parts.Modulatable<bool>().Labeled(nameof(DoSeek));
        DoSeek.IsMomentary = true;
        AssetSelector = parts.Make<AssetSelector>().OfKind(AssetKind.Video);

        Modulators.Add(Playing, SeekTarget, DoSeek);
    }

    public ModulatableValue<bool> DoSeek { get; set; }
    // The position in the clip, from 0 at the start to 1 at the end.
    public ModulatableValue<float> SeekTarget { get; set; }
    public ModulatableValue<bool> Playing { get; set; }
    public AssetSelector AssetSelector { get; set; }
}
