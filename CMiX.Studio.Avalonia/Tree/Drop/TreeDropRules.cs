// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Drop;

// The drop table of the tree. A stack takes a group, a scene, a texture and a filter, and makes a new scene for an entity, a camera or a light.
// An entity wears a group or a scene. A modifier moves in its own list, and another owner gets a copy.
// An entity, a camera or a light leaves its stack only if no other scene of that stack holds it.
public sealed class TreeDropRules
{
    // The list of the target that takes the item of the source for a drop inside. Only the kinds count here. Null when the target has no such list.
    public static TreeList? ListInside(TreeNode source, TreeNode target) =>
        target.Lists.FirstOrDefault(list => ActionIn(source, list) is not null);

    public static bool IsStack(TreeList list) =>
        list.OwnerItem is IStack stack && ReferenceEquals(stack.Stack, list.Manager);

    private static bool IsSceneContent(IControl item) => item is IModelEntity or Camera or LightEntity;

    // What the list does with the item of the source, by the kind of the list and of the item. Null when the list does not take the kind.
    private static DropAction? ActionIn(TreeNode source, TreeList list)
    {
        var item = source.Item;
        if (item is null)
            return null;

        if (ReferenceEquals(list.Manager, source.Owner))
            return DropAction.Move;

        if (source.List?.Group is ModifiersGroup)
            return list.Group is ModifiersGroup ? DropAction.Copy : null;

        if (IsStack(list))
        {
            if (IsSceneContent(item))
                return DropAction.MoveInNewScene;

            return item is Composition or Layer or ITextureSource or ITextureFilter ? DropAction.Move : null;
        }

        return list.Group switch
        {
            FiltersGroup => item is ITextureFilter ? DropAction.Move : null,
            EntitiesGroup => item is IModelEntity ? DropAction.Move : null,
            CamerasGroup => item is Camera ? DropAction.Move : null,
            LightsGroup => item is LightEntity ? DropAction.Move : null,
            TexturesGroup => ActionInTextures(item),
            TextureInputsGroup => item is ITextureSource ? DropAction.Move : null,
            _ => null
        };
    }

    private static DropAction? ActionInTextures(IControl item)
    {
        if (item is ITextureSource)
            return DropAction.Move;

        return item is Composition or Layer ? DropAction.Wear : null;
    }

    private static bool Accepts(IControl item, TreeList list) =>
        ListRules.CanHold(list.OwnerItem.GetType(), item.GetType());

    // The place of a drop, also when it leaves the item where it is. Null when the rules of the kinds refuse the drop.
    public static ListPlace? PlaceAt(TreeNode source, TreeNode target, DropPosition position)
    {
        if (source.Item is null || source.Owner is null)
            return null;

        if (position == DropPosition.Inside)
        {
            if (ListInside(source, target) is not { } inside)
                return null;

            return PlaceIn(source, target, inside, IndexInside(source, inside));
        }

        if (target.Item is null || target.List is not { } list)
            return null;

        return PlaceIn(source, target, list, DropIndexAt(target, position));
    }

    // A filter goes to the top of a stack. Every other item goes to the end of the list.
    private static int IndexInside(TreeNode source, TreeList list) =>
        source.Item is ITextureFilter && IsStack(list) ? 0 : list.Manager.ManagerData.Items.Count;

    private static ListPlace? PlaceIn(TreeNode source, TreeNode target, TreeList list, int index)
    {
        if (ActionIn(source, list) is not { } action)
            return null;

        if (target.IsOrIsUnder(source))
            return null;

        var place = new ListPlace(list.Manager, index) { Action = action };
        if (ReferenceEquals(list.Manager, source.Owner))
            return place;

        if (!Accepts(source.Item!, list))
            return null;

        // A list takes an item of another list only when it does not have the item already.
        if (action is DropAction.Move or DropAction.Wear && list.Manager.ManagerData.Items.Contains(source.Item!))
            return null;

        return place;
    }

    private static ListPlace? Resolve(TreeNode source, TreeNode target, DropPosition position)
    {
        if (PlaceAt(source, target, position) is not { } place)
            return null;

        // A drop that leaves the item where it is is not a drop.
        if (ReferenceEquals(place.List, source.Owner) && NewIndex(source, place.Index) == source.IndexInOwner)
            return null;

        return place;
    }

    // The list of the target that a drop at the position goes to.
    public static TreeList? ListAt(TreeNode source, TreeNode target, DropPosition position) =>
        position == DropPosition.Inside ? ListInside(source, target) : target.List;

    // The stack that holds the item after a drop into the list.
    private static PrefabManager? StackOfDrop(TreeNode target, TreeList list) =>
        IsStack(list) ? list.Manager : TreeEntryOrder.StackAbove(target)?.Manager;

    // The other scenes of the stack of the source that also hold its item, when the drop takes the item out of that stack.
    private static IReadOnlyList<Layer> ScenesSharing(TreeNode source, TreeNode target, TreeList list)
    {
        if (source.Item is not { } item || !IsSceneContent(item) || source.List?.OwnerItem is not Layer ownScene)
            return [];

        if (TreeEntryOrder.StackAbove(source)?.Manager is not { } stack || ReferenceEquals(stack, StackOfDrop(target, list)))
            return [];

        return ownScene.GetLayersHolding(item, stack.ManagerData.Items.OfType<Layer>());
    }

    // A group or a scene is in one stack only. The stack that holds the item of a worn row, when the drop puts the item into a second stack.
    // Null for every other drop.
    private static TreeList? OtherStackOf(TreeNode source, TreeList list)
    {
        if (source.Item is not (Composition or Layer) || source.IsInStack || !IsStack(list))
            return null;

        var held = TreeWalk.FindNode(RootOf(source).Children, row => IsInAnotherStack(row, source, list));
        return held?.List;
    }

    private static bool IsInAnotherStack(TreeNode row, TreeNode source, TreeList list) =>
        ReferenceEquals(row.Item, source.Item) && row.IsInStack && !ReferenceEquals(row.Owner, list.Manager);

    private static TreeNode RootOf(TreeNode node)
    {
        var root = node;
        while (root.Parent is { } parent)
            root = parent;

        return root;
    }

    // A drop that shared items block is still possible, so the user can read the reason.
    public bool CanDrop(TreeNode source, TreeNode target, DropPosition position) =>
        Resolve(source, target, position) is not null;

    public ListPlace? PlaceOf(TreeNode source, TreeNode target, DropPosition position) =>
        Resolve(source, target, position);

    // These entries are lit because a drop inside has no bar to show the place.
    public bool IsInsideTarget(TreeNode source, TreeNode target) =>
        Resolve(source, target, DropPosition.Inside) is not null;

    // The text of a drop onto the target that the rules refuse. Null when the target takes the drop, or when it is no place of the table.
    public string? BlockReason(TreeNode source, TreeNode target)
    {
        if (source.Item is null || source.Owner is null || ReferenceEquals(source, target))
            return null;

        var inside = ListInside(source, target);
        if ((inside ?? NeighborList(source, target)) is { } list && ReasonIn(source, target, list) is { } reason)
            return reason;

        if (inside is null && target.Item is Layer or IModelEntity)
            return TreeDropText.CannotHold(source.Item, target.Item.GetType());

        return null;
    }

    // The list of the target row, when it takes the kind of the source and the row is not under the source.
    private static TreeList? NeighborList(TreeNode source, TreeNode target) =>
        target.List is { } list && !target.IsOrIsUnder(source) && ActionIn(source, list) is not null ? list : null;

    private static string? ReasonIn(TreeNode source, TreeNode target, TreeList list)
    {
        var item = source.Item!;
        if (ReferenceEquals(list.Manager, source.Owner))
            return null;

        var ownerType = list.OwnerItem.GetType();
        if (!ListRules.CanHold(ownerType, item.GetType()))
            return TreeDropText.CannotHold(item, ownerType);

        if (ActionIn(source, list) is not { } action || RefusalIn(source, target, list, action) is not { } refusal)
            return null;

        if (refusal.Reason is { } reason)
            return reason;

        if (refusal.Blocking.Count == 0)
            return TreeDropText.CannotTake(list, source);

        if (ScenesSharing(source, target, list) is { Count: > 0 } sharing)
            return TreeDropText.AlsoHeldBy(sharing);

        return TreeDropText.SharesWithOtherLayers(refusal.Blocking);
    }

    // The outcome of a drop into another list that the list or the items refuse, in the order of the rules. Null when the drop is free.
    private static DropOutcome? RefusalIn(TreeNode source, TreeNode target, TreeList list, DropAction action)
    {
        var item = source.Item!;
        if (action is DropAction.Move or DropAction.Wear or DropAction.MoveInNewScene && list.Manager.CanAddExistingItem?.Invoke(item) == false)
            return DropOutcome.None;

        if (action is DropAction.Wear or DropAction.Copy)
            return null;

        if (OtherStackOf(source, list) is { } otherStack)
            return DropOutcome.None with { Reason = TreeDropText.AlreadyIn(source, otherStack.OwnerItem) };

        if (ScenesSharing(source, target, list) is { Count: > 0 } sharing)
            return new DropOutcome(false, sharing);

        if (item is IMoveRestricted restricted && restricted.GetItemsBlockingMove(source.Owner!.ManagerData.Items) is { Count: > 0 } blocking)
            return new DropOutcome(false, blocking);

        return null;
    }

    public bool IsNeighbor(TreeNode source, TreeNode target) =>
        Resolve(source, target, DropPosition.Before) is not null || Resolve(source, target, DropPosition.After) is not null;

    // The outcome of a drop that the rules refuse, read before any move. Null when the item moves or stays in its own list.
    public DropOutcome? RefusalOf(TreeNode source, TreeNode target, DropPosition position)
    {
        var list = ListAt(source, target, position);
        if (Resolve(source, target, position) is not { } place || list is null)
            return ReferenceEquals(source.Owner, list?.Manager) ? null : DropOutcome.None;

        if (ReferenceEquals(place.List, source.Owner) || place.Action == DropAction.Copy)
            return null;

        return RefusalIn(source, target, list, place.Action);
    }

    public string DescribeBlock(TreeNode source, TreeNode target, DropPosition position, IReadOnlyList<IPrefab> blocking) =>
        TreeDropText.DescribeBlock(source, target, position, blocking);

    internal static int DropIndexAt(TreeNode target, DropPosition position)
    {
        if (position == DropPosition.After)
            return target.IndexInOwner + 1;

        return target.IndexInOwner;
    }

    // The index is counted before the move.
    internal static int NewIndex(TreeNode source, int index)
    {
        var oldIndex = source.IndexInOwner;
        return index > oldIndex ? index - 1 : index;
    }
}
