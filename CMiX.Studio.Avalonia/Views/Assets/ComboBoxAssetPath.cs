// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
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

        Extensions = assetSelector.AcceptedExtensions;
        ResetCommand = assetSelector.FilePath.ResetCommand;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == SelectedItemProperty)
            SelectedPath = (change.NewValue as IAsset)?.FilePath;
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
            .Select(assetSelector.FindOrAddAsset)
            .Where(asset => asset is not null)
            .ToList();

        var first = assets.FirstOrDefault();
        if (first is null)
            return;

        assetSelector.Asset = first;
    }
}
