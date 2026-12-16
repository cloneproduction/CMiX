// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Assets;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Assets
{
    public class AssetRepository : ObservableObject
    {
        public SortableObservableCollection<FileAsset> Videos { get; } = new();
        public SortableObservableCollection<FileAsset> Images { get; } = new();
        public SortableObservableCollection<FileAsset> Geometries { get; } = new();
        public SortableObservableCollection<FileAsset> Luts { get; } = new();
        public SortableObservableCollection<FolderAsset> ImageSequences { get; } = new();

        public void Add(IAsset asset)
        {
            if (asset is FolderAsset folder)
            {
                ImageSequences.Add(folder);
                return;
            }

            if (asset is FileAsset file)
                ListOf(file.Kind).Add(file);
        }

        private SortableObservableCollection<FileAsset> ListOf(AssetKind kind) => kind switch
        {
            AssetKind.Image => Images,
            AssetKind.Geometry => Geometries,
            AssetKind.Video => Videos,
            AssetKind.Lut => Luts,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        public IAsset FindByPath(string path)
        {
            return Videos.FirstOrDefault(a => a.FilePath == path) as IAsset
                ?? Images.FirstOrDefault(a => a.FilePath == path) as IAsset
                ?? Geometries.FirstOrDefault(a => a.FilePath == path) as IAsset
                ?? Luts.FirstOrDefault(a => a.FilePath == path) as IAsset
                ?? ImageSequences.FirstOrDefault(a => a.FilePath == path) as IAsset;
        }
    }
}
