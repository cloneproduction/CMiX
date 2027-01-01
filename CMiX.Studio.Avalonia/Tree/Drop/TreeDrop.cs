// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Tree.Drop;

public sealed class TreeDrop
{
    private readonly TreeDropRules dropRules;
    private readonly Log log;
    private readonly StackRules stackRules;
    private readonly TransactionManager transactions;

    public TreeDrop(TreeDropRules dropRules, Log log, StackRules stackRules, TransactionManager transactions)
    {
        this.dropRules = dropRules;
        this.log = log;
        this.stackRules = stackRules;
        this.transactions = transactions;
    }

    // The drop itself. Each drop is one undo step.
    public DropOutcome Drop(TreeNode source, TreeNode target, DropPosition position)
    {
        if (dropRules.PlaceOf(source, target, position) is not { } place)
            return DropOutcome.None;

        var item = source.Item!;
        var owner = source.Owner!;
        if (ReferenceEquals(place.List, owner))
        {
            place.List.Edits.MoveItemTo(item, TreeDropRules.NewIndex(source, place.Index));
            return new DropOutcome(true, []);
        }

        if (dropRules.RefusalOf(source, target, position) is { } refusal)
            return refusal;

        return place.Action switch
        {
            DropAction.MoveInNewScene => MoveInNewScene(item, owner, place),
            DropAction.Wear => Wear(item, place),
            DropAction.Copy => Copy(item, place),
            _ => Move(source, place, TreeDropRules.ListAt(source, target, position)!)
        };
    }

    // A move into a stack or out of a stack also sets the output of the item.
    private DropOutcome Move(TreeNode source, ListPlace place, TreeList list)
    {
        var item = source.Item!;
        var owner = source.Owner!;
        var leavesAStack = source.List is { } from && TreeDropRules.IsStack(from);
        if (TreeDropRules.IsStack(list) || leavesAStack)
            return DropOutcome.From(stackRules.MoveItem(item, owner, place.List, place.Index));

        return DropOutcome.From(place.List.Edits.MoveItemToManager(item, owner, place.Index));
    }

    private DropOutcome MoveInNewScene(IControl item, PrefabManager owner, ListPlace place)
    {
        if (stackRules.MoveItemInNewScene(item, owner, place.List, place.Index) is not { } newScene)
            return DropOutcome.None;

        return new DropOutcome(true, []) { NewScene = newScene };
    }

    // The worn item and its place are one undo step.
    private DropOutcome Wear(IControl item, ListPlace place)
    {
        using (transactions.Begin())
        {
            place.List.Edits.AddExistingItem(item);
            if (!place.List.ManagerData.Items.Contains(item))
                return DropOutcome.None;

            place.List.Edits.MoveItemTo(item, place.Index);
            return new DropOutcome(true, []);
        }
    }

    // The copy and its place are one undo step.
    private DropOutcome Copy(IControl item, ListPlace place)
    {
        using (transactions.Begin())
        {
            if (place.List.Edits.DuplicateItem(item) is not { } copy)
                return DropOutcome.None;

            place.List.Edits.MoveItemTo(copy, place.Index);
            return new DropOutcome(true, []) { Copy = copy };
        }
    }

    public DropMove Move(TreeNode root, TreeNode source, TreeNode target, DropPosition position)
    {
        if (RefusalOfRemoved(source, target) is { } refusal)
            return new DropMove(refusal, null);

        var owner = position == DropPosition.Inside ? target : target.Parent;
        var movedItem = source.Item;
        var outcome = Drop(source, target, position);
        if (!outcome.Moved)
            return new DropMove(outcome, null);

        OpenHolders(owner);

        // Search under the holder only. A shared item is also under other scenes.
        var holder = HolderOf(owner ?? root, outcome);
        var landed = outcome.Copy ?? movedItem;
        var moved = TreeWalk.FindNode(holder.Children, node => ReferenceEquals(node.Item, landed));
        return new DropMove(outcome, moved);
    }

    // The outcome of a drop when the place or the item left the project. Null when both are in the tree.
    private static DropOutcome? RefusalOfRemoved(TreeNode source, TreeNode target)
    {
        if (!TreeWalk.IsInTree(target))
            return DropOutcome.None with { Reason = UiText.Of("The place is no longer in the project") };

        if (!TreeWalk.IsInTree(source))
            return DropOutcome.None with { Reason = UiText.Of("The item is no longer in the project") };

        return null;
    }

    // The row of the new scene, when the drop made one: another scene of the stack can hold the item too.
    private static TreeNode HolderOf(TreeNode owner, DropOutcome outcome)
    {
        if (outcome.NewScene is not { } newScene)
            return owner;

        return owner.Children.FirstOrDefault(node => ReferenceEquals(node.Item, newScene)) ?? owner;
    }

    // Each entry lands after the entry before it, so the entries keep their tree order. An entry that is in its place already does not move.
    public DropBlockMove MoveBlock(TreeNode root, IReadOnlyList<TreeNode> nodes, TreeNode target, DropPosition position)
    {
        if (RefusalOf(nodes, target, position) is { } refusal)
            return new DropBlockMove([], refusal);

        var moved = new List<TreeNode>();
        var anchor = target;
        var at = position;
        foreach (var source in nodes)
        {
            var move = Move(root, source, anchor, at);
            if ((move.MovedNode ?? StayingNodeOf(source, anchor, at, move.Outcome)) is not { } landed)
                return new DropBlockMove(moved, new DropRefusal(source, anchor, at, move.Outcome));

            moved.Add(landed);
            anchor = landed;
            at = DropPosition.After;
        }

        return new DropBlockMove(moved, null);
    }

    // Every entry of the block lands in the list of the target, so each entry is read against the target before any entry moves.
    private DropRefusal? RefusalOf(IReadOnlyList<TreeNode> nodes, TreeNode target, DropPosition position) =>
        nodes
            .Select(source => RefusalOf(source, target, position))
            .FirstOrDefault(refusal => refusal is not null);

    private DropRefusal? RefusalOf(TreeNode source, TreeNode target, DropPosition position)
    {
        var outcome = RefusalOfRemoved(source, target) ?? dropRules.RefusalOf(source, target, position);
        if (outcome is null)
            return null;

        return new DropRefusal(source, target, position, outcome);
    }

    // A drop in the list of the entry that moves nothing and has no reason leaves the entry in its place.
    private static TreeNode? StayingNodeOf(TreeNode source, TreeNode anchor, DropPosition position, DropOutcome outcome)
    {
        var list = position == DropPosition.Inside ? TreeDropRules.ListInside(source, anchor)?.Manager : anchor.Owner;
        return !outcome.Moved && outcome.Blocking.Count == 0 && ReferenceEquals(source.Owner, list) ? source : null;
    }

    public void LogBlock(TreeNode source, TreeNode target, DropPosition position, DropOutcome outcome)
    {
        if (outcome.Moved)
            return;

        if (outcome.Reason is { } reason)
        {
            log.Warning(TreeDropText.DescribeRefusal(source, target, position, reason));
            return;
        }

        if (outcome.Blocking.Count == 0)
            return;

        log.Warning(dropRules.DescribeBlock(source, target, position, outcome.Blocking));
    }

    public void LogError(TreeNode source, Exception exception) => log.Error(TreeDropText.DescribeError(source, exception));

    private static void OpenHolders(TreeNode? owner)
    {
        for (var holder = owner; holder is not null; holder = holder.Parent)
            holder.IsExpanded = true;
    }
}
