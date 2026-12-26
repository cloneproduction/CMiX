// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using CMiX.Core.Assets;
using CMiX.Core.Modulation;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tree.Badges;
using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

// A recount that changes a count recounts the entry above too.
internal sealed class EntryCounts
{
    private readonly TreeNode entry;
    private readonly EntryCounts? parentCounts;
    private int hiddenCount;

    public EntryCounts(TreeNode entry, EntryCounts? parentCounts)
    {
        this.entry = entry;
        this.parentCounts = parentCounts;
    }

    // A path with no asset counts as missing too.
    private bool IsMissingAsset =>
        entry.Item is IAssetTextureSource { AssetSelector: { } selector }
        && (selector.Asset is { FileExists: false } || (selector.Asset is null && !string.IsNullOrEmpty(selector.FilePath?.Value)));

    public int HiddenCount => hiddenCount;
    public bool HasHiddenEntries => hiddenCount > 0;

    public void Count()
    {
        UpdateIsOpen();
        entry.Badges.SetKindCounts(ComputeKindCounts());
        hiddenCount = ComputeHiddenCount();
        entry.Badges.HasHiddenEntries = HasHiddenEntries;
        entry.Badges.IsMissingAsset = IsMissingAsset;
        entry.Badges.SetMissingCount(ComputeMissingCount());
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

    public void WatchModulators()
    {
        if (entry.Item is IModulatable modulatable)
            modulatable.ModulatorManager.ManagerData.Items.CollectionChanged += OnModulatorsChanged;
    }

    public void UnwatchModulators()
    {
        if (entry.Item is IModulatable modulatable)
            modulatable.ModulatorManager.ManagerData.Items.CollectionChanged -= OnModulatorsChanged;
    }

    // An entry with no entries below is closed for its badges.
    public void UpdateIsOpen() => entry.Badges.IsOpen = entry.IsExpanded && entry.Children.Count > 0;

    public void RecountAll()
    {
        UpdateIsOpen();
        RecountKinds();
        RecountHidden();
        RecountMissing();
    }

    public void RecountHiddenAbove() => parentCounts?.RecountHidden();

    private List<KindCount> ComputeKindCounts()
    {
        var counts = new Dictionary<TreeCategory, int>();
        // A source row is no kind of its own: the rows under it count for the entry.
        foreach (var child in entry.Children.SelectMany(row => row.SourceOf is not null ? row.Children.ToArray() : [row]))
        {
            if (child.Category is not { } category)
                continue;

            counts[category] = counts.GetValueOrDefault(category) + 1;
        }

        var kindCounts = counts.Select(count => new KindCount(count.Key, count.Value)).ToList();
        if (entry.Item is IModulatable modulatable)
        {
            var modulators = KindCount.OfItems(TreeCategory.Modulator, modulatable.ModulatorManager.ManagerData.Items);
            if (modulators.Count > 0)
                kindCounts.Add(modulators);
        }

        return kindCounts;
    }

    private int ComputeMissingCount() => (IsMissingAsset ? 1 : 0) + entry.Children.Sum(child => child.Badges.MissingCount);

    private int ComputeHiddenCount() => entry.Children.Sum(child => (child.IsHidden ? 1 : 0) + child.HiddenCount);

    // The rows under a source row change what its owner holds.
    private void RecountKinds()
    {
        entry.Badges.SetKindCounts(ComputeKindCounts());
        if (entry.SourceOf is not null)
            parentCounts?.RecountKinds();
    }

    private void RecountMissing()
    {
        entry.Badges.IsMissingAsset = IsMissingAsset;
        var count = ComputeMissingCount();
        if (count == entry.Badges.MissingCount)
            return;

        entry.Badges.SetMissingCount(count);
        parentCounts?.RecountMissing();
    }

    private void RecountHidden()
    {
        var count = ComputeHiddenCount();
        if (count == hiddenCount)
            return;

        hiddenCount = count;
        entry.RaiseHiddenCountChanged();
        entry.Badges.HasHiddenEntries = HasHiddenEntries;

        parentCounts?.RecountHidden();
    }

    private void OnModulatorsChanged(object? sender, NotifyCollectionChangedEventArgs e) => RecountKinds();

    private void OnAssetSelectorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AssetSelector.Asset))
            RecountMissing();
    }
}
