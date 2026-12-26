// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Move;

namespace CMiX.Studio.Avalonia.Tree.Layout;

public sealed class TreeLayout
{
    private readonly IReadOnlyDictionary<TreeEntryKey, TreePlace> placeByKey;

    private TreeLayout(IReadOnlyList<TreePlace> places, IReadOnlyDictionary<TreeEntryKey, TreePlace> placeByKey, double totalHeight)
    {
        Places = places;
        this.placeByKey = placeByKey;
        TotalHeight = totalHeight;
    }

    public IReadOnlyList<TreePlace> Places { get; }

    public double TotalHeight { get; }

    // Null when the entry is under a closed card or not in the snapshot.
    public TreePlace? PlaceOf(TreeEntryKey key) => placeByKey.GetValueOrDefault(key);

    // The place of one entry, with no layout of the other entries. Null when the entry does not show.
    public static TreePlace? PlaceOf(TreeSnapshot snapshot, TreeEntryKey key, TreeSizes sizes)
    {
        var index = 0;
        foreach (var entry in snapshot.VisibleEntries())
        {
            if (entry.Key.Equals(key))
                return PlaceOf(entry, index * sizes.Pitch, sizes);

            index++;
        }

        return null;
    }

    public static TreeLayout Of(TreeSnapshot snapshot, TreeSizes sizes)
    {
        var places = new List<TreePlace>();
        AddPlaces(snapshot.Roots, sizes, places);
        var placeByKey = places.ToDictionary(place => place.Key);
        return new TreeLayout(places, placeByKey, TotalHeightOf(places.Count, sizes));
    }

    private static void AddPlaces(IEnumerable<TreeEntry> entries, TreeSizes sizes, List<TreePlace> places)
    {
        foreach (var entry in entries)
        {
            places.Add(PlaceOf(entry, places.Count * sizes.Pitch, sizes));
            if (entry.IsExpanded)
                AddPlaces(entry.Children, sizes, places);
        }
    }

    private static TreePlace PlaceOf(TreeEntry entry, double y, TreeSizes sizes) =>
        new(entry.Key, y, sizes.EntryHeight, TotalHeightOf(VisibleCountOf(entry), sizes), entry.Depth, entry.Depth * sizes.Indent, entry.Children.Count > 0);

    private static int VisibleCountOf(TreeEntry entry) =>
        1 + (entry.IsExpanded ? entry.Children.Sum(VisibleCountOf) : 0);

    private static double TotalHeightOf(int entryCount, TreeSizes sizes) =>
        entryCount == 0 ? 0 : entryCount * sizes.Pitch - sizes.Gap;
}
