// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Assets;

public class AssetSelector : ControlBase
{
    public AssetSelector(GenericValue<string> filePath,
                         AssetRepository assetRepository)
    {
        FilePath = filePath;
        FilePath.Value = string.Empty;
        AssetRepository = assetRepository;

        FilePath.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(GenericValue<string>.Value))
                OnPropertyChanged(nameof(Asset));
        };
    }

    public GenericValue<string> FilePath { get; set; }
    public AssetRepository AssetRepository { get; set; }

    // The kind of file that the selector takes. A folder is always taken.
    public AssetKind Kind { get; private set; }

    public AssetSelector OfKind(AssetKind kind)
    {
        Kind = kind;
        return this;
    }

    public IAsset Asset
    {
        get
        {
            var result = AssetRepository.FindByPath(FilePath.Value);
            if (!Takes(result))
                return null;
            return result;
        }
        set
        {
            if (value is not null && Takes(value))
                FilePath.Value = value.FilePath;
        }
    }

    public IAsset CreateAssetFromPath(string path)
    {
        path = TakenPath(path);

        // A folder is an image sequence.
        if (Directory.Exists(path))
            return new FolderAsset(path);
        if (!File.Exists(path))
            return null;
        if (!AssetTypes.TryResolve(path, out var kind))
            return null;
        if (kind != Kind)
            return null;

        return new FileAsset(path, kind);
    }

    private bool Takes(IAsset asset)
    {
        if (asset is FileAsset file)
            return file.Kind == Kind;
        return true;
    }

    // A Video selector plays the folder of an image as an image sequence.
    private string TakenPath(string path)
    {
        if (Kind != AssetKind.Video || !File.Exists(path))
            return path;
        if (!AssetTypes.TryResolve(path, out var kind) || kind != AssetKind.Image)
            return path;
        return Path.GetDirectoryName(path);
    }

    public void SetAssetFromPath(string filePath)
    {
        filePath = TakenPath(filePath);
        var existing = AssetRepository.FindByPath(filePath);
        if (existing is not null) { Asset = existing; return; }
        var asset = CreateAssetFromPath(filePath);
        if (asset is null)
            return;
        AssetRepository.Add(asset);
        Asset = asset;
    }

    public override void FromModel(IControlModel model)
    {
        var m = (AssetSelectorModel)model;
        if (!string.IsNullOrEmpty(m.FilePath.Value))
            FilePath.FromModel(m.FilePath);

        if (string.IsNullOrEmpty(FilePath.Value))
            return;

        var existing = AssetRepository.FindByPath(FilePath.Value);
        if (existing is not null) { Asset = existing; return; }

        var asset = CreateAssetFromPath(FilePath.Value);
        if (asset is null)
            return;
        AssetRepository.Add(asset);
        Asset = asset;
    }
}
