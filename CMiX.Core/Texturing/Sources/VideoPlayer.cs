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
        FPS = parts.Value<float>().Labeled(nameof(FPS));
        AssetSelector = parts.Make<AssetSelector>().OfKind(AssetKind.Video);

        Modulators.Add(Playing, SeekTarget, DoSeek, Speed, Volume);

        AssetSelector.FilePath.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(GenericValue<string>.Value))
                UpdateMediaKind();
        };
    }

    private static readonly PlayMode[] NoPlayModes = [];
    private static readonly PlayMode[] PlayModesOfHapOnly = [Hap.Playback.PlayMode.PingPong, Hap.Playback.PlayMode.PlayOnceAndEject];

    private MediaKind mediaKind;

    // The kind of the selected path. None while no path is selected.
    public MediaKind MediaKind => mediaKind;
    public bool TakesDirection => mediaKind is MediaKind.None or MediaKind.Hap;
    public bool TakesVolume => mediaKind is not MediaKind.ImageSequence;
    public bool TakesSpeed => mediaKind is not MediaKind.ImageSequence;
    public bool TakesFPS => mediaKind is MediaKind.None or MediaKind.ImageSequence;

    // The play modes that the selected media cannot play. The view greys them out.
    public IReadOnlyList<PlayMode> PlayModesNotTaken
    {
        get
        {
            if (mediaKind is MediaKind.None or MediaKind.Hap)
                return NoPlayModes;
            return PlayModesOfHapOnly;
        }
    }

    // The asset is not in the repository yet while a model loads: then the path gives the kind.
    private void UpdateMediaKind()
    {
        var asset = AssetSelector.Asset;
        MediaKind kind;
        if (asset is not null)
            kind = MediaKinds.Of(asset);
        else
            kind = MediaKinds.Of(AssetSelector.FilePath.Value);

        if (kind == mediaKind)
            return;
        mediaKind = kind;
        OnPropertyChanged(nameof(MediaKind));
        OnPropertyChanged(nameof(TakesDirection));
        OnPropertyChanged(nameof(TakesVolume));
        OnPropertyChanged(nameof(TakesSpeed));
        OnPropertyChanged(nameof(TakesFPS));
        OnPropertyChanged(nameof(PlayModesNotTaken));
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
    // The rate of an image sequence, in frames per second.
    public GenericValue<float> FPS { get; set; }
    public AssetSelector AssetSelector { get; set; }
}
