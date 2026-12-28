// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Add;

// The line of an add in the tree: where the new row comes, and its kind. A content in a new scene has the kind of the scene.
public sealed record TreeAddLine(TreeAddPlace Place, TreeCategory Category)
{
    public static TreeAddLine Of(TreeAddPlace place, TreeCategory category) =>
        new(place, place.IsInNewScene ? TreeCategory.Composable : category);

    // The entries are the shown rows in tree order. A row that is not shown gives the line to its nearest shown parent.
    public TreeLinePlace PlaceIn(IReadOnlyList<TreeEntry> entries, TreeLayout layout, TreeSizes sizes, TreeSearchFilter filter)
    {
        var parent = ShownEntryFrom(Place.Owner, entries);
        var indent = parent is null ? 0 : (parent.Depth + 1) * sizes.Indent;
        var below = BelowIn(ShownChildren(parent, entries), parent, layout, sizes, filter) ?? BelowRow(parent, layout, sizes);
        return new TreeLinePlace(below, indent);
    }

    private static TreeEntry? ShownEntryFrom(TreeNode owner, IReadOnlyList<TreeEntry> entries)
    {
        for (var node = owner; node is not null; node = node.Parent)
        {
            if (entries.FirstOrDefault(entry => ReferenceEquals(entry.Node, node)) is { } entry)
                return entry;
        }

        return null;
    }

    // Only the children of the owner itself count. A closed owner shows none.
    private IReadOnlyList<TreeEntry> ShownChildren(TreeEntry? parent, IReadOnlyList<TreeEntry> entries)
    {
        if (parent is null)
            return Place.Owner.Parent is null ? entries.Where(entry => entry.Depth == 0).ToList() : [];

        return ReferenceEquals(parent.Node, Place.Owner) && parent.IsExpanded ? parent.Children : [];
    }

    // Null when the list is hidden, or when no shown row of the owner comes before the new one.
    private double? BelowIn(IReadOnlyList<TreeEntry> children, TreeEntry? parent, TreeLayout layout, TreeSizes sizes, TreeSearchFilter filter)
    {
        var (list, index) = (Place.Place.List, Place.Place.Index);
        var items = list.ManagerData.Items;
        var rows = RowsByItem(children, list);
        if (items.Skip(index).Select(rows.GetValueOrDefault).FirstOrDefault(row => row is not null) is { } next)
            return layout.PlaceOf(next.Key)?.Y;

        if (items.Take(index).Reverse().Select(rows.GetValueOrDefault).FirstOrDefault(row => row is not null) is { } before)
            return BelowArea(before, layout, sizes);

        var isHidden = items.Count > 0 || !filter.ShowsKind(Category);
        if (isHidden || parent is null)
            return null;

        var order = parent.OrderOf(list);
        return children.LastOrDefault(child => parent.OrderOf(child.List) < order) is { } last ? BelowArea(last, layout, sizes) : null;
    }

    private static Dictionary<IControl, TreeEntry> RowsByItem(IReadOnlyList<TreeEntry> children, PrefabManager list)
    {
        var rows = new Dictionary<IControl, TreeEntry>(ReferenceEqualityComparer.Instance);
        foreach (var child in children)
        {
            if (ReferenceEquals(child.List, list) && child.Node?.Item is { } item)
                rows.TryAdd(item, child);
        }

        return rows;
    }

    // Under the last shown row inside the row.
    private static double? BelowArea(TreeEntry row, TreeLayout layout, TreeSizes sizes) =>
        layout.PlaceOf(row.Key) is { } place ? place.Y + place.AreaHeight + sizes.Gap : null;

    private static double BelowRow(TreeEntry? row, TreeLayout layout, TreeSizes sizes) =>
        row is not null && layout.PlaceOf(row.Key) is { } place ? place.Y + sizes.Pitch : 0;
}
