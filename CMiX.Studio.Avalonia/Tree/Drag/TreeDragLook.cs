// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.ViewModels.Tree;

namespace CMiX.Studio.Avalonia.Tree.Drag
{
    // The tree during a drag: the entries and the layout of the current candidate, the light of each entry and the drop target.
    public sealed class TreeDragLook
    {
        private readonly IReadOnlyDictionary<TreeEntryKey, TreeEntry> liveEntries;
        private readonly TreeLight light;
        private readonly TreeBlock block;
        private TreeEntryKey? holder;
        private bool isHolderRead;
        private bool? isSameParent;

        private TreeDragLook(TreeCandidate candidate, IReadOnlyList<TreeEntry> entries, IReadOnlyDictionary<TreeEntryKey, TreeEntry> liveEntries,
            TreeLight light, TreeBlock block)
        {
            Candidate = candidate;
            Entries = entries;
            this.liveEntries = liveEntries;
            this.light = light;
            this.block = block;
        }

        public TreeCandidate Candidate { get; }

        // The visible entries of the candidate. An entry that the live tree does not have shows the node of its model.
        public IReadOnlyList<TreeEntry> Entries { get; }

        public TreeLayout Layout => Candidate.Layout;

        public TreeEntryKey Dragged => Candidate.Place.Key;

        // Null for a reorder in the same parent: the moving entry shows the place.
        public TreeNode? DropTarget => IsSameParent ? null : HolderNode;

        public TreeNode? HolderNode => Holder is { } key ? liveEntries.GetValueOrDefault(key)?.Node : null;

        private bool IsSameParent => isSameParent ??= Equals(Dragged.Parent, block.Pressed.Key.Parent);

        private TreeEntryKey? Holder
        {
            get
            {
                if (!isHolderRead)
                {
                    holder = Candidate.LiveHolderIn(liveEntries);
                    isHolderRead = true;
                }

                return holder;
            }
        }

        public static TreeDragLook Of(TreeLiveEntries live, TreeEntry source, TreeCandidate candidate, TreeLight light) =>
            Of(live, TreeBlock.Of(source), candidate, light);

        public static TreeDragLook Of(TreeLiveEntries live, TreeBlock block, TreeCandidate candidate, TreeLight light)
        {
            var entries = candidate.Snapshot.VisibleEntries().Select(entry => entry.Node != null ? entry : entry with { Node = live.NodeOf(entry.Key.Model) }).ToArray();
            return new TreeDragLook(candidate, entries, live.ByKey, light, block);
        }

        // An entry that the live tree does not have is new in the candidate: the moved entry or its list. It stays bright.
        public TreeEntryLight LightOf(TreeEntryKey key)
        {
            if (key.Equals(Dragged) || IsOtherEntryOfTheBlock(key))
                return TreeEntryLight.Dragged;

            return liveEntries.ContainsKey(key) && !light.IsBright(key) ? TreeEntryLight.Dimmed : TreeEntryLight.Rest;
        }

        // The other entries of the block land next to the pressed entry, under the same parent.
        private bool IsOtherEntryOfTheBlock(TreeEntryKey key) =>
            block.Entries.Count > 1 && Equals(key.Parent, Dragged.Parent) && block.Entries.Any(entry => ReferenceEquals(entry.Key.Model, key.Model));
    }
}
