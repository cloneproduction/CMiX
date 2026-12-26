// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

// The source row: the last row of a scene or a texture with own filters. The Scene row holds the entities, the cameras and the lights.
public sealed partial class TreeNode
{
    public const string SceneRowHeader = "Scene";
    public const string SourceRowHeader = "Source";

    private TreeNode? sourceRow;

    // The item whose source the row shows. Null for an entry that is not a source row.
    public IControl? SourceOf { get; }

    // The last child of a scene or a texture with own filters. Null when the item has no own filter.
    public TreeNode? SourceRow => sourceRow;

    // The list that the eye of a Scene row hides. The engine draws nothing of the scene when its entities are hidden.
    public PrefabManager? ListToHide => SourceOf is Layer scene ? scene.ModelEntityManager : null;

    // The list of the own filters of a scene or a texture. Null for another item.
    public static PrefabManager? OwnFiltersOf(object? item)
    {
        if (item is not (Layer or ITextureSource))
            return null;

        return (item as ITextureModifiable)?.TextureModifierManager;
    }

    // The lists that the source row of the item shows, in their order.
    public static IReadOnlyList<PrefabManager> ListsOfSourceRow(IControl item) =>
        TreeGroup.GroupsOf(item).Where(IsShownBySourceRow).Select(group => group.Manager).ToArray();

    private static bool ShowsSourceRow(IControl? item) =>
        OwnFiltersOf(item) is { } filters && filters.ManagerData.Items.Count > 0;

    private static bool IsShownBySourceRow(TreeGroup group) => group is LayerGroup;

    // The colour of a source row is the colour of its owner. The rows under a Scene row take the next colour, as under the scene.
    private static bool OpensComposableLevel(TreeNode parent, IControl? sourceOf) =>
        sourceOf is null && parent.Category == TreeCategory.Composable && (parent.Item ?? parent.SourceOf) is not null;

    private TreeNode CreateSourceRow(IReadOnlyList<TreeGroup> groups) =>
        new(host, this, null, null, Item is Layer ? SceneRowHeader : SourceRowHeader, groups, Item);

    // The first own filter makes the source row, and the last one removes it.
    private void UpdateSourceRow()
    {
        var shows = ShowsSourceRow(Item);
        if (shows == sourceRow is not null)
            return;

        if (shows)
            AddSourceRow();
        else
            RemoveSourceRow();
    }

    // The rows of the lists of the source row go under the new row. They keep their open state.
    private void AddSourceRow()
    {
        var moved = lists.Where(shown => IsShownBySourceRow(shown.Group)).ToArray();
        var rows = Children.Where(child => moved.Contains(child.List)).ToArray();
        foreach (var shown in moved)
        {
            RemoveChildren(StartOf(shown), Children.Count(child => ReferenceEquals(child.List, shown)));
            lists = lists.Where(own => !ReferenceEquals(own, shown)).ToArray();
            shown.Dispose();
        }

        sourceRow = CreateSourceRow(moved.Select(shown => shown.Group).ToArray());
        Children.Add(sourceRow);
        CopyOpenStates(rows, sourceRow.Children);
    }

    // The rows of the source row go back under the item, in the order of its lists. They keep their open state.
    private void RemoveSourceRow()
    {
        var row = sourceRow!;
        var rows = row.Children.ToArray();
        sourceRow = null;
        host.NodeRemoved(row);
        Children.Remove(row);
        row.Dispose();

        var added = new List<TreeList>();
        lists = TreeGroup.GroupsOf(Item).Select(group => OwnListOf(group) ?? NewList(group, added)).ToArray();
        foreach (var shown in added)
            InsertChildren(shown, StartOf(shown), shown.Manager.ManagerData.Items);

        CopyOpenStates(rows, Children);
    }

    private TreeList? OwnListOf(TreeGroup group) => lists.FirstOrDefault(own => ReferenceEquals(own.Manager, group.Manager));

    private TreeList NewList(TreeGroup group, List<TreeList> added)
    {
        var shown = new TreeList(this, group);
        added.Add(shown);
        return shown;
    }

    private static void CopyOpenStates(IEnumerable<TreeNode> before, IEnumerable<TreeNode> after)
    {
        var byItem = new Dictionary<IControl, TreeNode>(ReferenceEqualityComparer.Instance);
        foreach (var node in before)
            if (node.Item is { } item)
                byItem.TryAdd(item, node);

        foreach (var node in after)
        {
            if (node.Item is null || !byItem.TryGetValue(node.Item, out var old))
                continue;

            node.IsExpanded = old.IsExpanded;
            CopyOpenStates(old.Children, node.Children);
        }
    }
}
