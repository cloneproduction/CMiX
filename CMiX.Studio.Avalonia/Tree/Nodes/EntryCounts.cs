// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using CMiX.Core.BaseControls;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.ViewModels.Tree;

namespace CMiX.Studio.Avalonia.Tree.Nodes
{
    // A recount that changes a count recounts the entry above too.
    internal sealed class EntryCounts
    {
        private readonly TreeNode entry;
        private readonly EntryCounts? parentCounts;
        private IReadOnlyList<KindCount> kindCounts = Array.Empty<KindCount>();
        private int missingCount;
        private int hiddenCount;

        public EntryCounts(TreeNode entry, EntryCounts? parentCounts)
        {
            this.entry = entry;
            this.parentCounts = parentCounts;
        }

        public IReadOnlyList<KindCount> KindCounts => kindCounts;
        public bool HasKindCounts => kindCounts.Count > 0;

        public IReadOnlyList<KindCount> ShownKindCounts =>
            kindCounts.Count <= TreeNode.MaxShownKindCounts ? kindCounts : kindCounts.Take(TreeNode.MaxShownKindCounts).ToList();

        public int MoreKindsCount => Math.Max(0, kindCounts.Count - TreeNode.MaxShownKindCounts);

        public string MoreKindsDescription =>
            string.Join(Environment.NewLine, kindCounts.Skip(TreeNode.MaxShownKindCounts).Select(count => count.Description));

        // A path with no asset counts as missing too.
        public bool IsMissingAsset =>
            entry.Item is IAssetTextureSource { AssetSelector: { } selector }
            && (selector.Asset is { FileExists: false } || (selector.Asset == null && !string.IsNullOrEmpty(selector.FilePath?.Value)));

        public int MissingCount => missingCount;
        public bool HasMissingAssets => missingCount > 0;
        public int HiddenCount => hiddenCount;
        public bool HasHiddenEntries => hiddenCount > 0;

        public void Count()
        {
            kindCounts = ComputeKindCounts();
            hiddenCount = ComputeHiddenCount();
            missingCount = ComputeMissingCount();
        }

        public void WatchAsset()
        {
            if (entry.Item is IAssetTextureSource { AssetSelector: { } selector })
                selector.PropertyChanged += OnAssetSelectorChanged;
        }

        public void UnwatchAsset()
        {
            if (entry.Item is IAssetTextureSource { AssetSelector: { } selector })
                selector.PropertyChanged -= OnAssetSelectorChanged;
        }

        public void RecountAll()
        {
            RecountKinds();
            RecountHidden();
            RecountMissing();
        }

        public void RecountHiddenAbove() => parentCounts?.RecountHidden();

        private List<KindCount> ComputeKindCounts()
        {
            var counts = new Dictionary<TreeCategory, int>();
            foreach (var child in entry.Children)
            {
                if (child.Category is not { } category)
                    continue;

                var number = child.Item != null ? 1 : child.Children.Count;
                if (number > 0)
                    counts[category] = counts.GetValueOrDefault(category) + number;
            }

            return counts.Select(count => new KindCount(count.Key, count.Value)).ToList();
        }

        private int ComputeMissingCount() => (IsMissingAsset ? 1 : 0) + entry.Children.Sum(child => child.MissingCount);

        private int ComputeHiddenCount() => entry.Children.Sum(child => (child.IsHidden ? 1 : 0) + child.HiddenCount);

        // The entries under a group change what its parent holds.
        private void RecountKinds()
        {
            kindCounts = ComputeKindCounts();
            entry.RaiseKindCountsChanged();
            if (entry.Item == null)
                parentCounts?.RecountKinds();
        }

        private void RecountMissing()
        {
            var count = ComputeMissingCount();
            if (count == missingCount)
                return;

            missingCount = count;
            entry.RaiseMissingCountChanged();
            parentCounts?.RecountMissing();
        }

        private void RecountHidden()
        {
            var count = ComputeHiddenCount();
            if (count == hiddenCount)
                return;

            var had = HasHiddenEntries;
            hiddenCount = count;
            entry.RaiseHiddenCountChanged();
            if (had != HasHiddenEntries)
                entry.RaiseHasHiddenEntriesChanged();

            parentCounts?.RecountHidden();
        }

        private void OnAssetSelectorChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AssetSelector.Asset))
                RecountMissing();
        }
    }
}
