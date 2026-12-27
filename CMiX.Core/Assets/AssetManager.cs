// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.BaseControls;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Assets;

public partial class AssetManager : ControlBase
{
    public AssetManager(AssetRepository assetRepository)
    {
        AssetRepository = assetRepository;
    }

    public AssetRepository AssetRepository { get; set; }

    [ObservableProperty]
    private bool imagesIsExpanded = true;

    [ObservableProperty]
    private bool videosIsExpanded = true;

    [ObservableProperty]
    private bool geometriesIsExpanded = true;

    [ObservableProperty]
    private bool imageSequencesIsExpanded = true;

    [ObservableProperty]
    private bool lutsIsExpanded = true;

    public List<string> CollectAssetFilePaths(IEnumerable<string> paths)
    {
        var result = new List<string>();
        foreach (var path in paths)
        {
            if (File.Exists(path))
                result.Add(path);
            else if (Directory.Exists(path))
                result.AddRange(EnumerateAssetFilePaths(new DirectoryInfo(path)));
        }
        return result;
    }

    public List<string> EnumerateAssetFilePaths(DirectoryInfo directoryInfo)
    {
        var paths = new List<string>();
        foreach (var file in directoryInfo.EnumerateFiles("*", SearchOption.AllDirectories))
            paths.Add(file.FullName);
        return paths;
    }

    public void CreateAssetFromPath(string path)
    {
        if (!File.Exists(path))
            return;
        if (!AssetTypes.TryResolve(path, out var kind))
            return;

        AssetRepository.Add(new FileAsset(path, kind));
    }
}
