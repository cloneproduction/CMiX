// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

// The Scene row: the last row of a scene with own filters. It holds the entities, the cameras and the lights.
public sealed partial class TreeNode
{
    public const string SceneRowHeader = "Scene";

    private TreeNode? sceneRow;

    // The scene whose entities, cameras and lights the row shows. Null for an entry that is not a Scene row.
    public Layer? SceneOf { get; }

    // The last child of a scene with own filters. Null when the item is not a scene or has no own filter.
    public TreeNode? SceneRow => sceneRow;

    // The list whose Hidden is the eye of a Scene row. The render then hides the entities, the cameras and the lights of the scene.
    public PrefabManager? ListToHide => SceneOf?.ModelEntityManager;

    // The list of the own filters of a scene. Null for another item.
    public static PrefabManager? SceneFiltersOf(object? item) => (item as Layer)?.TextureModifierManager;

    // The lists that the Scene row of the scene shows, in their order.
    public static IReadOnlyList<PrefabManager> ListsOfSceneRow(Layer scene) =>
        TreeGroup.GroupsOf(scene).Where(IsShownBySceneRow).Select(group => group.Manager).ToArray();

    private static bool ShowsSceneRow(IControl? item) =>
        SceneFiltersOf(item) is { } filters && filters.ManagerData.Items.Count > 0;

    private static bool IsShownBySceneRow(TreeGroup group) => group is LayerGroup;

    // The colour of a Scene row is the colour of its scene. The rows under a Scene row take the next colour, as under the scene.
    private static bool OpensComposableLevel(TreeNode parent, Layer? sceneOf) =>
        sceneOf is null && parent.Category == TreeCategory.Composable && (parent.Item ?? parent.SceneOf) is not null;

    private TreeNode CreateSceneRow(IReadOnlyList<TreeGroup> groups) =>
        new(host, this, null, null, SceneRowHeader, groups, (Layer)Item!);

    // The first own filter makes the Scene row, and the last one removes it.
    private void UpdateSceneRow()
    {
        var shows = ShowsSceneRow(Item);
        if (shows == sceneRow is not null)
            return;

        if (shows)
            AddSceneRow();
        else
            RemoveSceneRow();
    }

    // The rows of the lists of the Scene row go under the new row. They keep their open state.
    private void AddSceneRow()
    {
        var moved = lists.Where(shown => IsShownBySceneRow(shown.Group)).ToArray();
        var rows = Children.Where(child => moved.Contains(child.List)).ToArray();
        foreach (var shown in moved)
        {
            RemoveChildren(StartOf(shown), Children.Count(child => ReferenceEquals(child.List, shown)));
            lists = lists.Where(own => !ReferenceEquals(own, shown)).ToArray();
            shown.Dispose();
        }

        sceneRow = CreateSceneRow(moved.Select(shown => shown.Group).ToArray());
        Children.Add(sceneRow);
        CopyOpenStates(rows, sceneRow.Children);
    }

    // The rows of the Scene row go back under the scene, in the order of its lists. They keep their open state.
    private void RemoveSceneRow()
    {
        var row = sceneRow!;
        var rows = row.Children.ToArray();
        sceneRow = null;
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
