// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Foundation;
using CMiX.Foundation.Undo;

namespace CMiX.Core.Compositing;

// The rules of the stack actions: add an item with its output, add content with its scene, group items, move an item with its output.
public class StackRules
{
    private readonly OutputRules outputRules;
    private readonly TransactionManager transactions;

    public StackRules(OutputRules outputRules, TransactionManager transactions)
    {
        this.outputRules = outputRules;
        this.transactions = transactions;
    }

    // Adds a scene with the name of the content at the index of the stack, then the content into it. One undo step.
    // A type that no list of a scene holds adds nothing and gives null.
    public IControl AddItemInNewScene(PrefabManager stack, Type contentType, int index)
    {
        if (stack is null || ListOfContent(contentType) is null)
            return null;

        IControl content = null;
        stack.Edits.AddItemAt(typeof(Layer), index, added =>
        {
            var scene = (Layer)added;
            ListOfContent(contentType)(scene).Edits.AddItem(contentType, item => content = item);

            if (content is IPrefab prefab)
                scene.Name.Value = prefab.Name.Value;

            // A root item on output 0 shows on no output.
            if (IsRoot(stack))
                scene.SelectedOutput.Value = 1;
        });

        return content;
    }

    // Adds a scene with the name of the content at the index of the stack, then moves the content into it. One undo step.
    // At the root the scene gets the output that the content showed on.
    // A content that is not in the source, that the stack refuses, or that no list of a scene holds, changes nothing and gives null.
    public IControl MoveItemInNewScene(IControl content, PrefabManager source, PrefabManager stack, int index)
    {
        if (content is null || source is null || stack is null || ListOfContent(content.GetType()) is not { } listOf)
            return null;

        if (!source.ManagerData.Items.Contains(content))
            return null;

        if (stack.CanAddExistingItem?.Invoke(content) == false)
            return null;

        var output = outputRules.OutputAfterMoveToTheRoot(source);

        IControl newScene = null;
        stack.Edits.AddItem(typeof(Layer), added =>
        {
            var scene = (Layer)added;
            newScene = scene;
            stack.Edits.MoveItemTo(scene, index);
            listOf(scene).Edits.MoveItemToManager(content, source, 0);

            if (content is IPrefab prefab)
                scene.Name.Value = prefab.Name.Value;

            if (IsRoot(stack))
                scene.SelectedOutput.Value = output;
        });

        return newScene;
    }

    // Adds an item at the index of the stack. At the root it gets output 1, in a group output 0. One undo step.
    public IControl AddItem(PrefabManager stack, Type type, int index)
    {
        if (stack is null || type is null)
            return null;

        IControl item = null;
        stack.Edits.AddItemAt(type, index, added =>
        {
            item = added;
            WriteOutput(added, IsRoot(stack) ? 1 : 0);
        });

        return item;
    }

    // Puts the items into a new group at the place of the active item. The items keep their order in the group. One undo step.
    // At the root the group gets the output of its first item from the front that shows on an output. In a group it gets output 0.
    // An active item that is not one of the items, an item that is not in the stack, or an item that cannot leave the stack,
    // changes nothing and gives null.
    public IControl GroupItems(PrefabManager stack, IReadOnlyList<IControl> items, IControl activeItem)
    {
        if (stack is null || items is null || items.Count == 0 || !items.Contains(activeItem))
            return null;

        var stackItems = stack.ManagerData.Items;
        if (items.Any(item => !stackItems.Contains(item)))
            return null;

        var ordered = items.Distinct().OrderBy(stackItems.IndexOf).ToList();
        if (ordered.Any(item => !CanLeaveStack(item, stackItems)))
            return null;

        // The items above the active item leave the stack, so the group ends at the place of the active item.
        var index = stackItems.IndexOf(activeItem);
        var groupOutput = ordered.Select(item => outputRules.OutputOf(item, stack)).FirstOrDefault(output => output != 0);

        IControl group = null;
        stack.Edits.AddItem(typeof(Composition), added =>
        {
            group = added;
            stack.Edits.MoveItemTo(group, index);

            var groupStack = ((IStack)group).Stack;
            var outputs = ordered.Select(item => outputRules.OutputAfterMove(item, stack, groupStack)).ToList();
            for (var i = 0; i < ordered.Count; i++)
            {
                groupStack.Edits.MoveItemToManager(ordered[i], stack, i);
                WriteOutput(ordered[i], outputs[i]);
            }

            WriteOutput(group, IsRoot(stack) ? groupOutput : 0);
        });

        return group;
    }

    // Moves an item to another stack and sets its output by OutputRules. One undo step.
    // A move that is not done writes no output.
    public MoveResult MoveItem(IControl item, PrefabManager source, PrefabManager target, int index)
    {
        if (item is null || source is null || target is null)
            return MoveResult.None;

        var output = outputRules.OutputAfterMove(item, source, target);
        using (transactions.Begin())
        {
            var result = target.Edits.MoveItemToManager(item, source, index);
            if (!result.Moved)
                return result;

            WriteOutput(item, output);
            return result;
        }
    }

    // False for an item that shares items with other items of its stack: it cannot leave the stack.
    public static bool CanLeaveStack(IControl item, IEnumerable<IControl> stackItems)
    {
        if (item is not IMoveRestricted restricted)
            return true;

        return restricted.GetItemsBlockingMove(stackItems).Count == 0;
    }

    private bool IsRoot(PrefabManager stack) => !outputRules.FollowsItsGroup(stack);

    private static void WriteOutput(IControl item, int output)
    {
        if (item is IComposable composable)
            composable.SelectedOutput.Value = output;
    }

    // The list of a scene that holds the content type: entities, cameras or lights. Null for another type.
    private static Func<Layer, PrefabManager> ListOfContent(Type contentType)
    {
        if (contentType is null)
            return null;

        if (typeof(IModelEntity).IsAssignableFrom(contentType))
            return scene => scene.ModelEntityManager;

        if (typeof(Camera).IsAssignableFrom(contentType))
            return scene => scene.CameraManager;

        if (typeof(LightEntity).IsAssignableFrom(contentType))
            return scene => scene.LightManager;

        return null;
    }
}
