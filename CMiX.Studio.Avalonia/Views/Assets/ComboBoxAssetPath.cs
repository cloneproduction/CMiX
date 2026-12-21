// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Assets;
using CMiX.UI.Controls.Paths;

namespace CMiX.Studio.Avalonia.Views.Assets;

// The ComboBoxPath of the Studio. The DataContext is an AssetSelector: a path the user
// chooses or drops becomes an asset of its repository.
public class ComboBoxAssetPath : ComboBoxPath
{
    public ComboBoxAssetPath()
    {
        FileTypeName = "Assets";
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (DataContext is not AssetSelector assetSelector)
            return;

        // A Video selector takes an image too: it plays the folder of the image.
        if (assetSelector.Kind == AssetKind.Video)
        {
            Extensions = [.. AssetTypes.ExtensionsOf(AssetKind.Video), .. AssetTypes.ExtensionsOf(AssetKind.Image)];
            return;
        }

        Extensions = AssetTypes.ExtensionsOf(assetSelector.Kind);
    }

    protected override void OnPathChosen(string path)
    {
        base.OnPathChosen(path);

        if (DataContext is AssetSelector assetSelector)
            assetSelector.SetAssetFromPath(path);
    }

    protected override void OnPathsDropped(IReadOnlyList<string> paths)
    {
        base.OnPathsDropped(paths);

        if (DataContext is not AssetSelector assetSelector)
            return;

        var assets = paths
            .Select(assetSelector.CreateAssetFromPath)
            .Where(asset => asset is not null)
            .ToList();

        foreach (var asset in assets)
            assetSelector.AssetRepository.Add(asset);

        var first = assets.FirstOrDefault();
        if (first is null)
            return;

        assetSelector.Asset = first;
        assetSelector.FilePath.Value = first.FilePath;
    }
}
