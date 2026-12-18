// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Drag
{
    // One drag of an entry or of a block of the tree: the candidates of the live tree and the one that the pointer picks.
    public sealed class TreeDrag
    {
        private readonly TreeCandidates candidates;
        private readonly TreePick pick;

        private TreeLiveEntries liveEntries = TreeLiveEntries.Of(new TreeSnapshot(Array.Empty<TreeEntry>()));
        private TreeBlock? block;
        private TreeEntry? source;
        private IReadOnlyList<TreeCandidate> made = Array.Empty<TreeCandidate>();
        private TreeLight? light;

        public TreeDrag(TreeCandidates candidates, TreePick pick, TreeDragNodes nodes, TreePress press)
        {
            this.candidates = candidates;
            this.pick = pick;
            Nodes = nodes;
            Press = press;
        }

        // The pressed entry and the selected entries that go with it, with the candidates of the live tree.
        public static TreeDrag Start(ProjectTree tree, TreeNode pressed, TreePress press, TreePick pick, TreeSizes sizes)
        {
            var service = tree.DropRules;
            var snapshot = TreeSnapshot.Of(tree.Roots);
            var nodes = TreeDragNodes.Of(snapshot, pressed, tree.SelectedNodes);
            var drag = new TreeDrag(new TreeCandidates(new TreeSlots(service), service, sizes), pick, nodes, press);
            drag.MakeCandidates(snapshot);
            return drag;
        }

        public TreeDragNodes Nodes { get; }

        public TreeNode Pressed => Nodes.Pressed;

        public TreePress Press { get; }

        public IReadOnlyList<TreeCandidate> Candidates => made;

        // Null before the first pick, and when no place takes the entry.
        public TreeDragLook? Look { get; private set; }

        // A card that opens during the drag has new places, so the candidates are made again.
        public void MakeCandidates(TreeSnapshot snapshot)
        {
            liveEntries = TreeLiveEntries.Of(snapshot);
            block = Nodes.BlockIn(liveEntries);
            source = block?.Pressed;
            made = block is not null ? candidates.Of(snapshot, block) : Array.Empty<TreeCandidate>();
            light = source is not null ? TreeBrightEntries.Of(liveEntries, source, made) : null;
        }

        // The look stays the same object while the pick does not change.
        public TreeDragLook? PickAt(TreePoint pointer)
        {
            if (block is null || light is null || made.Count == 0)
                return Look = null;

            var picked = Look is { } shown ? pick.NearestOrCurrent(made, shown.Candidate, Press, pointer) : pick.Nearest(made, Press, pointer);
            if (!ReferenceEquals(picked, Look?.Candidate))
                Look = TreeDragLook.Of(liveEntries, block, picked, light);

            return Look;
        }

        // A key of the grab picks the candidate itself, with no pointer.
        public TreeDragLook? PickCandidate(TreeCandidate candidate)
        {
            if (block is null || light is null)
                return Look = null;

            if (!ReferenceEquals(candidate, Look?.Candidate))
                Look = TreeDragLook.Of(liveEntries, block, candidate, light);

            return Look;
        }

        // The slot of the entry itself: a drop there moves nothing.
        public bool IsAtItsOwnPlace() => Look is { } look && ReferenceEquals(look.Candidate.Slot.Target, Pressed);
    }
}
