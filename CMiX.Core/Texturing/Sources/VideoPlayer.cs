// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Assets;
using CMiX.Core.Modulation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CMiX.Hap.Playback;

namespace CMiX.Core.Texturing.Sources;

public class VideoPlayer : TextureSourceBase, IAssetTextureSource
{
    public VideoPlayer(PartFactory parts) : base(parts)
    {
        SeekTarget = parts.Modulatable<float>().Labeled(nameof(SeekTarget));
        Playing = parts.Modulatable<bool>().Labeled(nameof(Playing));
        DoSeek = parts.Modulatable<bool>().Labeled(nameof(DoSeek));
        DoSeek.IsMomentary = true;
        Speed = parts.Modulatable<float>().Labeled(nameof(Speed));
        Volume = parts.Modulatable<float>().Labeled(nameof(Volume));
        PlayMode = parts.Value<PlayMode>().Labeled(nameof(PlayMode));
        Direction = parts.Value<PlayDirection>().Labeled(nameof(Direction));
        AssetSelector = parts.Make<AssetSelector>().OfKind(AssetKind.Video);

        Modulators.Add(Playing, SeekTarget, DoSeek, Speed, Volume);

        AssetSelector.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName != nameof(AssetSelector.Asset))
                return;
            OnPropertyChanged(nameof(TakesHapOptions));
            OnPropertyChanged(nameof(HapOnlyPlayModes));
        };
    }

    private static readonly PlayMode[] NoPlayModes = [];
    private static readonly PlayMode[] PlayModesOfHap = [Hap.Playback.PlayMode.PingPong, Hap.Playback.PlayMode.PlayOnceAndEject];

    // True while no file is selected, or when the file is HAP. Else the HAP options have no effect.
    public bool TakesHapOptions => AssetSelector.Asset is not FileAsset file || file.IsHap;

    // The play modes that the selected file cannot play. The view greys them out.
    public IReadOnlyList<PlayMode> HapOnlyPlayModes
    {
        get
        {
            if (TakesHapOptions)
                return NoPlayModes;
            return PlayModesOfHap;
        }
    }

    public ModulatableValue<bool> DoSeek { get; set; }
    // The position in the clip, from 0 at the start to 1 at the end.
    public ModulatableValue<float> SeekTarget { get; set; }
    public ModulatableValue<bool> Playing { get; set; }
    public ModulatableValue<float> Speed { get; set; }
    public ModulatableValue<float> Volume { get; set; }
    // PingPong, PlayOnceAndEject and Direction work only on a HAP file.
    public GenericValue<PlayMode> PlayMode { get; set; }
    public GenericValue<PlayDirection> Direction { get; set; }
    public AssetSelector AssetSelector { get; set; }
}
