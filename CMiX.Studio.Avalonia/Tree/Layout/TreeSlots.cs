// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.ViewModels.Tree;

namespace CMiX.Studio.Avalonia.Tree.Layout
{
    // The slots of the visible tree where the source can land, in tree order, one per list and index.
    public sealed class TreeSlots
    {
        private readonly TreeDropRules dropRules;

        public TreeSlots(TreeDropRules dropRules)
        {
            this.dropRules = dropRules;
        }

        public IReadOnlyList<TreeSlot> Of(TreeSnapshot snapshot, TreeNode source)
        {
            if (source.Item == null || source.Owner == null)
                return Array.Empty<TreeSlot>();

            var slots = new List<SlotAtDepth>();
            CollectEntries(snapshot.Roots, source, slots);
            return OnePerListPlace(slots);
        }

        private void CollectEntries(IEnumerable<TreeEntry> entries, TreeNode source, List<SlotAtDepth> slots)
        {
            foreach (var entry in entries)
            {
                if (entry.Node is not { } node)
                    continue;

                if (ReferenceEquals(node, source))
                    slots.Add(CurrentSlotOf(entry, node));
                else
                    CollectEntry(entry, node, source, slots);
            }
        }

        private void CollectEntry(TreeEntry entry, TreeNode node, TreeNode source, List<SlotAtDepth> slots)
        {
            Add(entry, node, DropPosition.Before, source, slots);
            if (OffersInside(entry))
                AddInside(entry, node, source, slots);

            if (entry.IsExpanded)
                CollectEntries(entry.Children, source, slots);

            Add(entry, node, DropPosition.After, source, slots);
        }

        private void Add(TreeEntry entry, TreeNode node, DropPosition position, TreeNode source, List<SlotAtDepth> slots)
        {
            if (dropRules.PlaceOf(source, node, position) is { } listPlace)
                slots.Add(new SlotAtDepth(new TreeSlot(node, position, listPlace, entry.Key), entry.Depth));
        }

        private void AddInside(TreeEntry entry, TreeNode node, TreeNode source, List<SlotAtDepth> slots)
        {
            if (dropRules.PlaceOf(source, node, DropPosition.Inside) is { } listPlace)
                slots.Add(new SlotAtDepth(new TreeSlot(node, DropPosition.Inside, listPlace, entry.Key), entry.Depth));
            else
                AddInsideHiddenGroups(entry, node, source, slots);
        }

        // A drop Inside the card lands in its empty list of the kind of the source.
        private void AddInsideHiddenGroups(TreeEntry entry, TreeNode node, TreeNode source, List<SlotAtDepth> slots)
        {
            foreach (var group in node.Children.Where(IsHiddenGroup))
                if (dropRules.PlaceOf(source, group, DropPosition.Inside) is { } listPlace)
                    slots.Add(new SlotAtDepth(new TreeSlot(group, DropPosition.Inside, listPlace, entry.Key), entry.Depth + 1));
        }

        private static bool IsHiddenGroup(TreeNode node) => node.Group != null && node.Children.Count == 0;

        // The drag opens a closed card with entries first, then the slots are made again.
        private static bool OffersInside(TreeEntry entry) =>
            entry.IsCard && (entry.IsExpanded || entry.Children.Count == 0);

        private static SlotAtDepth CurrentSlotOf(TreeEntry entry, TreeNode source)
        {
            var owner = source.Owner!;
            var listPlace = new ListPlace(owner, owner.ManagerData.Items.IndexOf(source.Item!));
            return new SlotAtDepth(new TreeSlot(source, DropPosition.Before, listPlace, entry.Key), entry.Depth);
        }

        private static IReadOnlyList<TreeSlot> OnePerListPlace(List<SlotAtDepth> slots)
        {
            var kept = slots.GroupBy(atDepth => atDepth.Slot.ListPlace).Select(Deepest).ToHashSet();
            return slots.Where(kept.Contains).Select(atDepth => atDepth.Slot).ToArray();
        }

        // At one depth, Before wins over After and After wins over Inside, as in TreeDropSlots.
        private static SlotAtDepth Deepest(IEnumerable<SlotAtDepth> sameListPlace) =>
            sameListPlace.OrderByDescending(atDepth => atDepth.Depth).ThenBy(atDepth => atDepth.Slot.Position).First();

        private sealed record SlotAtDepth(TreeSlot Slot, int Depth);
    }
}
