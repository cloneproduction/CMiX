// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Assets
{
    public class AssetDirectory : ObservableObject, IAsset, IDisposable
    {
        public AssetDirectory()
        {
            Assets = new SortableObservableCollection<IAsset>();
            Assets.CollectionChanged += CollectionChanged;
            IsExpanded = false;
            IsSelected = false;
        }

        public AssetDirectory(string name) : this()
        {
            Name = name;
        }

        public SortableObservableCollection<IAsset> Assets { get; set; }

        private bool _fileExists;
        public bool FileExists
        {
            get => _fileExists;
            set => SetProperty(ref _fileExists, value);
        }

        private string _name;
        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }


        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }

        private string _filePath;
        public string FilePath
        {
            get => _filePath;
            set => SetProperty(ref _filePath, value);
        }



        private bool _isExpanded = false;
        public bool IsExpanded
        {
            get => _isExpanded;
            set => SetProperty(ref _isExpanded, value);
        }


        public void AddAsset(IAsset asset)
        {
            Assets.AddSorted(asset, c => c.Name);
        }

        public void SortAssets()
        {
            Assets.Sort(c => c.Name);
        }

        public void CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.OldItems is not null)
            {
                foreach (var item in e.OldItems.OfType<INotifyPropertyChanged>())
                    item.PropertyChanged -= item_PropertyChanged;
            }
            if (e.NewItems is not null)
            {
                foreach (var item in e.NewItems.OfType<INotifyPropertyChanged>())
                    item.PropertyChanged += item_PropertyChanged;
            }
        }

        public void item_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Name))
                SortAssets();
        }


        public void Dispose()
        {
            foreach (var asset in this.Assets)
            {
                if (asset is IDisposable)
                    ((IDisposable)asset).Dispose();
            }
            this.Assets.Clear();
        }
    }
}
