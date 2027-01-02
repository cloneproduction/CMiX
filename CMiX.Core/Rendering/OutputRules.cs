// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Prefabs.Visibility;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;

namespace CMiX.Core.Rendering;

// The rules of the output of an item: the output that a stack shows on, and the output after a move.
public class OutputRules
{
    private readonly ControlRepository repository;
    private readonly VisibleItemsProcessor visibleItems;

    public OutputRules(ControlRepository repository, VisibleItemsProcessor visibleItems)
    {
        this.repository = repository;
        this.visibleItems = visibleItems;
    }

    // The output that the items of a stack show on: the output of the root item above the stack.
    // The root stack and a stack under no root item give 0.
    public int OutputOf(PrefabManager stack) => OutputAbove(stack.Collection, []);

    // The output of one use: SelectedOutput at the root, the output of the group above it in any other stack.
    public int OutputOf(IControl item, PrefabManager stack)
    {
        if (IsRoot(stack.Collection))
            return OutputOfRootItem(item);

        return OutputOf(stack);
    }

    // The root items above a stack: the output of the stack comes from one of them. The root stack gives no item.
    public IReadOnlyList<IComposable> RootItemsAbove(PrefabManager stack)
    {
        var items = new List<IComposable>();
        AddRootItemsAbove(stack.Collection, items, []);
        return items;
    }

    // The outputs that the visible items of the root stack use, from the lowest, each one time. A root filter and output 0 give none.
    public IReadOnlyList<int> UsedOutputs(PrefabManager stack) =>
        visibleItems.GetVisibleIds(stack)
            .Select(repository.GetControl)
            .Where(item => item is not ITextureFilter)
            .Select(item => OutputOf(item, stack))
            .Where(output => output != 0)
            .Distinct()
            .Order()
            .ToArray();

    // True for a use in a group: the inspector shows Output greyed out, with the output of the group.
    public bool FollowsItsGroup(PrefabManager stack) => !IsRoot(stack.Collection);

    // The SelectedOutput of an item after a move from the source stack to the target stack.
    // A move inside the root stack keeps it. A move into the root stack gives OutputAfterMoveToTheRoot.
    // A move into a group gives 0 only when the item has no other use at the root.
    public int OutputAfterMove(IControl item, PrefabManager source, PrefabManager target)
    {
        if (IsRoot(target.Collection))
        {
            if (IsRoot(source.Collection))
                return OutputOfRootItem(item);

            return OutputAfterMoveToTheRoot(source);
        }

        if (HasUseAtTheRootOutside(item, source.Collection))
            return OutputOfRootItem(item);

        return 0;
    }

    // The SelectedOutput of an item that comes to the root stack from a list under a root item: the output that the list showed on.
    // A list that showed on no output gives 1: a root item on output 0 shows on no output.
    public int OutputAfterMoveToTheRoot(PrefabManager source)
    {
        var shown = OutputOf(source);
        if (shown == 0)
            return 1;

        return shown;
    }

    private bool HasUseAtTheRootOutside(IControl item, CollectionManager source)
    {
        foreach (var list in repository.ListsOf(item))
        {
            if (list != source && IsRoot(list))
                return true;
        }

        return false;
    }

    private static bool IsRoot(CollectionManager list) => list.Owner is Project;

    private int OutputAbove(CollectionManager list, HashSet<CollectionManager> visited)
    {
        if (list.Owner is null or Project)
            return 0;

        // A list that is already on the path is a loop: it gives no output.
        if (!visited.Add(list))
            return 0;

        foreach (var parent in repository.ListsOf(list.Owner))
        {
            if (IsRoot(parent))
                return OutputOfRootItem(list.Owner);

            var output = OutputAbove(parent, visited);
            if (output != 0)
                return output;
        }

        return 0;
    }

    private void AddRootItemsAbove(CollectionManager list, List<IComposable> items, HashSet<CollectionManager> visited)
    {
        if (list.Owner is null or Project)
            return;

        if (!visited.Add(list))
            return;

        foreach (var parent in repository.ListsOf(list.Owner))
        {
            if (!IsRoot(parent))
                AddRootItemsAbove(parent, items, visited);
            else if (list.Owner is IComposable composable && !items.Contains(composable))
                items.Add(composable);
        }
    }

    private static int OutputOfRootItem(IControl item)
    {
        if (item is IComposable composable)
            return composable.SelectedOutput.Value;

        return 0;
    }
}
