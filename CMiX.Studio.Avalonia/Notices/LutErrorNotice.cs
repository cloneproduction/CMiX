// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using CMiX.Core.Prefabs;
using LutFilter = CMiX.Core.Texturing.Filters.ColorEncoderLUTZ;

namespace CMiX.Studio.Avalonia.Notices
{
    // Sends a new error of the .cube file of a LUT filter to the footer. It watches every LUT filter of the project,
    // also when the card of the filter is not on screen.
    public sealed class LutErrorNotice
    {
        private readonly ControlRepository repository;
        private readonly NoticeLog notices;
        private readonly HashSet<LutFilter> filters = new();

        public LutErrorNotice(ControlRepository repository, NoticeLog notices)
        {
            this.repository = repository;
            this.notices = notices;
        }

        // The host calls this once, before the project loads.
        public void Attach()
        {
            repository.Controls.CollectionChanged += OnControlsChanged;
            WatchAll();
        }

        private void OnControlsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                ReleaseAll();
                WatchAll();
                return;
            }

            if (e.OldItems is not null)
            {
                foreach (var item in e.OldItems)
                    Release(item);
            }

            if (e.NewItems is not null)
            {
                foreach (var item in e.NewItems)
                    Watch(item);
            }
        }

        private void WatchAll()
        {
            foreach (var control in repository.Controls)
                Watch(control);
        }

        private void ReleaseAll()
        {
            foreach (var filter in filters)
                filter.PropertyChanged -= OnFilterChanged;
            filters.Clear();
        }

        private void Watch(object? item)
        {
            if (item is LutFilter filter && filters.Add(filter))
                filter.PropertyChanged += OnFilterChanged;
        }

        private void Release(object? item)
        {
            if (item is LutFilter filter && filters.Remove(filter))
                filter.PropertyChanged -= OnFilterChanged;
        }

        private void OnFilterChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(LutFilter.LutError) || sender is not LutFilter filter)
                return;

            var error = filter.LutError;
            if (string.IsNullOrEmpty(error))
                return;

            notices.Error($"LUT: {Path.GetFileName(filter.LutFile.FilePath.Value)}: {error}");
        }
    }
}
