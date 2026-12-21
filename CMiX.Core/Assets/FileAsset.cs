// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;

namespace CMiX.Core.Assets;

// An image, a video or a geometry file. The kind tells which one.
public class FileAsset : IAsset
{
    public FileAsset(string path, AssetKind kind)
    {
        FilePath = path;
        Kind = kind;
        IsHap = kind == AssetKind.Video && HapFile.IsHap(path);
    }

    public AssetKind Kind { get; }

    // True for a video that the HAP player plays. It is read once, from the index of the file.
    public bool IsHap { get; }

    public bool FileExists
    {
        get => File.Exists(FilePath);
    }

    public string Name
    {
        get => Path.GetFileNameWithoutExtension(FilePath);
    }

    public bool IsSelected { get; set; }
    public string FilePath { get; set; }
}
