// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Drop;

// An item moves in its own list, or to the list of the same kind of another owner.
// A layer moves to another composition only if it shares no item with a layer that stays.
public sealed class TreeDropRules
{
    private static bool TakesDropOf(TreeNode source, TreeNode target) =>
        TakesDropOfByKind(source, target) && ListOfTargetAccepts(source, target);

    // Only the kind counts here, not ListRules.CanHold.
    private static bool TakesDropOfByKind(TreeNode source, TreeNode target)
    {
        if (target.IsOrIsUnder(source))
            return false;

        // A group takes an item of another list only when it does not have the item already.
        if (target.Item is null)
            return ListInside(source, target) is { } list
                && KindOfItem(source) is { } kind
                && KindOfGroup(target) == kind
                && (ReferenceEquals(list.Manager, source.Owner) || !list.Manager.ManagerData.Items.Contains(source.Item!));

        if (target.Owner is null)
            return false;

        return ReferenceEquals(source.Owner, target.Owner)
            || CanMoveBetweenListsByKind(source, target);
    }

    private static bool ListOfTargetAccepts(TreeNode source, TreeNode target) =>
        target.Item is null
            ? Accepts(source.Item!, ListInside(source, target))
            : ReferenceEquals(source.Owner, target.Owner) || Accepts(source.Item!, target.List);

    private static TreeNode? GroupUnder(TreeNode source, TreeNode target)
    {
        var layerOnComposition = target.Item is Composition && source.Item is Layer;
        var itemOnLayer = target.Item is Layer && source.Item is not Layer;
        if (!(layerOnComposition || itemOnLayer) || KindOfItem(source) is not { } kind)
            return null;

        return target.Children.FirstOrDefault(child => KindOfGroup(child) == kind);
    }

    public static TreeNode InsideOf(TreeNode source, TreeNode target) =>
        GroupUnder(source, target) ?? target;

    // The list that takes a drop inside the target. Null when the entry shows no list.
    public static TreeList? ListInside(TreeNode source, TreeNode target) =>
        InsideOf(source, target).Lists.FirstOrDefault();

    private static Type? KindOfItem(TreeNode item) => item.List?.Kind;

    private static Type? KindOfGroup(TreeNode group) =>
        group.Item is null ? group.Group?.GetType() : null;

    private static bool Accepts(IControl item, TreeList? list) =>
        list is null || ListRules.CanHold(list.OwnerItem.GetType(), item.GetType());

    private static bool CanMoveBetweenLists(TreeNode source, TreeNode target) =>
        CanMoveBetweenListsByKind(source, target) && Accepts(source.Item!, target.List);

    private static bool CanMoveBetweenListsByKind(TreeNode source, TreeNode target) =>
        KindOfItem(source) is { } kind
        && kind == KindOfItem(target)
        && target.Owner is not null
        && !ReferenceEquals(source.Owner, target.Owner)
        && !target.Owner.ManagerData.Items.Contains(source.Item!);

    private static IReadOnlyList<Layer> LayersSharing(TreeNode source)
    {
        if (TreeEntryOrder.CompositionOf(source) is not { Item: Composition composition } || source.Parent?.Parent?.Item is not Layer ownLayer)
            return [];

        if (source.Item is null || !typeof(LayerGroup).IsAssignableFrom(source.List?.Kind))
            return [];

        return ownLayer.GetLayersHolding(source.Item, composition.LayerManager.ManagerData.Items.OfType<Layer>());
    }

    // A drop that shared items block is still possible, so the user can read the reason.
    public bool CanDrop(TreeNode source, TreeNode target, DropPosition position) =>
        Resolve(source, target, position) is not null;

    public ListPlace? PlaceOf(TreeNode source, TreeNode target, DropPosition position) =>
        Resolve(source, target, position);

    // These entries are lit because a drop inside has no bar to show the place.
    public bool IsInsideTarget(TreeNode source, TreeNode target) =>
        source.Item is not null && source.Owner is not null
        && TakesDropOf(source, InsideOf(source, target))
        && Resolve(source, target, DropPosition.Inside) is not null;

    public bool IsTargetByKind(TreeNode source, TreeNode target) =>
        source.Item is not null && source.Owner is not null
        && TakesDropOfByKind(source, InsideOf(source, target));

    public string? BlockReason(TreeNode source, TreeNode target)
    {
        if (source.Item is null || source.Owner is null || target.IsOrIsUnder(source) || ListOf(source, target) is not { } list)
            return null;

        if (ReferenceEquals(list.Manager, source.Owner))
            return null;

        var ownerType = list.OwnerItem.GetType();
        if (!ListRules.CanHold(ownerType, source.Item.GetType()))
            return TreeDropText.CannotHold(source.Item, ownerType);

        if (list.Manager.CanAddExistingItem?.Invoke(source.Item) == false)
            return TreeDropText.CannotTake(list, source);

        if (ReferenceEquals(TreeEntryOrder.CompositionOf(source), TreeEntryOrder.CompositionOf(target)))
            return null;

        if (source.Item is not Layer && LayersSharing(source) is { Count: > 0 } sharing)
            return TreeDropText.AlsoHeldBy(sharing);

        if (source.Item is IMoveRestricted restricted && restricted.GetItemsBlockingMove(source.Owner.ManagerData.Items) is { Count: > 0 } blocking)
            return TreeDropText.SharesWithOtherLayers(blocking);

        return null;
    }

    private static TreeList? ListOf(TreeNode source, TreeNode target)
    {
        var inside = InsideOf(source, target);
        if (inside.Item is null)
            return ListInside(source, target);

        return inside.List;
    }

    public bool IsNeighbor(TreeNode source, TreeNode target) =>
        source.Item is not null && source.Owner is not null
        && TakesDropOf(source, target)
        && (Resolve(source, target, DropPosition.Before) is not null || Resolve(source, target, DropPosition.After) is not null);

    public DropOutcome Drop(TreeNode source, TreeNode target, DropPosition position)
    {
        var resolved = Resolve(source, target, position);
        if (resolved is null)
            return DropOutcome.None;

        var (list, index) = resolved.Value;
        var item = source.Item!;
        var owner = source.Owner!;
        if (ReferenceEquals(list, owner))
        {
            list.MoveItemTo(item, NewIndex(source, index));
            return new DropOutcome(true, []);
        }

        if (SharingOf(source, target) is { Count: > 0 } sharing)
            return new DropOutcome(false, sharing);

        return DropOutcome.From(list.MoveItemToManager(item, owner, index));
    }

    // The outcome of a drop that the rules refuse, read before any move. Null when the item moves or stays in its own list.
    public DropOutcome? RefusalOf(TreeNode source, TreeNode target, DropPosition position)
    {
        if (Resolve(source, target, position) is not { } place)
            return ReferenceEquals(source.Owner, ListAt(source, target, position)) ? null : DropOutcome.None;

        if (ReferenceEquals(place.List, source.Owner))
            return null;

        if (SharingOf(source, target) is { Count: > 0 } sharing)
            return new DropOutcome(false, sharing);

        if (place.List.CanAddExistingItem?.Invoke(source.Item!) == false)
            return DropOutcome.None;

        return source.Item is IMoveRestricted restricted && restricted.GetItemsBlockingMove(source.Owner!.ManagerData.Items) is { Count: > 0 } blocking
            ? new DropOutcome(false, blocking)
            : null;
    }

    private static PrefabManager? ListAt(TreeNode source, TreeNode target, DropPosition position) =>
        position == DropPosition.Inside ? ListInside(source, target)?.Manager : target.Owner;

    // An item of a layer goes to another composition only if no other layer of its composition uses it.
    private static IReadOnlyList<IPrefab> SharingOf(TreeNode source, TreeNode target) =>
        source.Item is not Layer && !ReferenceEquals(TreeEntryOrder.CompositionOf(source), TreeEntryOrder.CompositionOf(target))
            ? LayersSharing(source).Cast<IPrefab>().ToList()
            : [];

    public string DescribeBlock(TreeNode source, TreeNode target, IReadOnlyList<IPrefab> blocking) =>
        TreeDropText.DescribeBlock(source, target, blocking);

    private static ListPlace? Resolve(TreeNode source, TreeNode target, DropPosition position)
    {
        if (source.Item is null || source.Owner is null)
            return null;

        if (target.IsOrIsUnder(source))
            return null;

        ListPlace place;
        if (position == DropPosition.Inside)
        {
            if (ListInside(source, target) is not { } list)
                return null;

            if (!TakesDropOf(source, InsideOf(source, target)))
                return null;

            place = new ListPlace(list.Manager, list.Manager.ManagerData.Items.Count);
        }
        else
        {
            if (target.Item is null || target.Owner is null)
                return null;

            var sameList = ReferenceEquals(source.Owner, target.Owner);
            var layerToLayerList = source.Item is Layer && target.Item is Layer;
            if (!sameList && !layerToLayerList && !CanMoveBetweenLists(source, target))
                return null;

            var index = DropIndexAt(target, position);
            place = new ListPlace(target.Owner, index);
        }

        // A drop that leaves the item where it is is not a drop.
        if (ReferenceEquals(place.List, source.Owner) && NewIndex(source, place.Index) == source.IndexInOwner)
            return null;

        return place;
    }

    internal static int DropIndexAt(TreeNode target, DropPosition position)
    {
        if (position == DropPosition.After)
            return target.IndexInOwner + 1;

        return target.IndexInOwner;
    }

    // The index is counted before the move.
    private static int NewIndex(TreeNode source, int index)
    {
        var oldIndex = source.IndexInOwner;
        return index > oldIndex ? index - 1 : index;
    }
}
