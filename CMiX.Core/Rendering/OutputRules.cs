// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;

namespace CMiX.Core.Rendering;

// The rules of the output of an item: the output that a stack shows on, and the output after a move.
public class OutputRules
{
    private readonly ControlRepository repository;

    public OutputRules(ControlRepository repository)
    {
        this.repository = repository;
    }

    // The output that the items of a stack show on: the output of the root item above the stack.
    // The root stack and a stack under no root item give 0.
    public int OutputOf(PrefabManager stack) => OutputAbove(stack.Collection, []);

    // The output of an item after a move: the shown output in the root stack, 0 in every other stack.
    // A move from the root stack gives 0: the caller keeps the SelectedOutput of the item.
    public int OutputAfterMove(PrefabManager source, PrefabManager target)
    {
        if (!IsRoot(target.Collection))
            return 0;

        return OutputOf(source);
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

    private static int OutputOfRootItem(IControl item)
    {
        if (item is IComposable composable)
            return composable.SelectedOutput.Value;

        return 0;
    }
}
