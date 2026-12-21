// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;

namespace CMiX.Core.Assets;

// Tells a HAP clip, a video and an image sequence apart. The Studio and the engine use the same rule.
public static class MediaKinds
{
    // Reads the head of a video file once. A folder is not listed.
    public static MediaKind Of(string path)
    {
        if (string.IsNullOrEmpty(path))
            return MediaKind.None;
        if (Directory.Exists(path))
            return MediaKind.ImageSequence;
        if (!AssetTypes.TryResolve(path, out var kind))
            return MediaKind.None;
        if (kind != AssetKind.Video)
            return MediaKind.None;
        if (HapFile.IsHap(path))
            return MediaKind.Hap;

        return MediaKind.Video;
    }

    // Reads nothing from the disk: a FileAsset reads its IsHap when it is made.
    public static MediaKind Of(IAsset asset)
    {
        if (asset is FolderAsset)
            return MediaKind.ImageSequence;
        if (asset is not FileAsset file)
            return MediaKind.None;
        if (file.Kind != AssetKind.Video)
            return MediaKind.None;
        if (file.IsHap)
            return MediaKind.Hap;

        return MediaKind.Video;
    }
}
