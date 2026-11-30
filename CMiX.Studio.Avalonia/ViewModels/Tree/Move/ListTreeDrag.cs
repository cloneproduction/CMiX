// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.ViewModels.Tree.Layout;
using CMiX.Studio.Avalonia.ViewModels.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree.Rows;

namespace CMiX.Studio.Avalonia.ViewModels.Tree.Move
{
    // One drag of a row or of a block of the tree: the candidates of the live tree and the one that the pointer picks.
    public sealed class ListTreeDrag
    {
        private readonly ListTreeCandidates candidates;
        private readonly ListTreePick pick;

        private ListTreeLiveRows liveRows = ListTreeLiveRows.Of(new ListTreeSnapshot(Array.Empty<ListTreeRow>()));
        private ListTreeBlock? block;
        private ListTreeRow? source;
        private IReadOnlyList<ListTreeCandidate> made = Array.Empty<ListTreeCandidate>();
        private ListTreeLight? light;

        public ListTreeDrag(ListTreeCandidates candidates, ListTreePick pick, ListTreeDragNodes nodes, ListTreePress press)
        {
            this.candidates = candidates;
            this.pick = pick;
            Nodes = nodes;
            Press = press;
        }

        // The pressed row and the selected rows that go with it, with the candidates of the live tree.
        public static ListTreeDrag Start(ProjectTree tree, TreeNode pressed, ListTreePress press, ListTreePick pick, ListTreeSizes sizes)
        {
            var service = tree.DropRules;
            var snapshot = ListTreeSnapshot.Of(tree.Roots);
            var nodes = ListTreeDragNodes.Of(snapshot, pressed, tree.SelectedNodes);
            var drag = new ListTreeDrag(new ListTreeCandidates(new ListTreeSlots(service), service, sizes), pick, nodes, press);
            drag.MakeCandidates(snapshot);
            return drag;
        }

        public ListTreeDragNodes Nodes { get; }

        public TreeNode Pressed => Nodes.Pressed;

        public ListTreePress Press { get; }

        public IReadOnlyList<ListTreeCandidate> Candidates => made;

        // Null before the first pick, and when no place takes the row.
        public ListTreeDragLook? Look { get; private set; }

        // A card that opens during the drag has new places, so the candidates are made again.
        public void MakeCandidates(ListTreeSnapshot snapshot)
        {
            liveRows = ListTreeLiveRows.Of(snapshot);
            block = Nodes.BlockIn(liveRows);
            source = block?.Pressed;
            made = block != null ? candidates.Of(snapshot, block) : Array.Empty<ListTreeCandidate>();
            light = source != null ? ListTreeBrightRows.Of(liveRows, source, made) : null;
        }

        // The look stays the same object while the pick does not change.
        public ListTreeDragLook? PickAt(ListTreePoint pointer)
        {
            if (block == null || light == null || made.Count == 0)
                return Look = null;

            var picked = Look is { } shown ? pick.NearestOrCurrent(made, shown.Candidate, Press, pointer) : pick.Nearest(made, Press, pointer);
            if (!ReferenceEquals(picked, Look?.Candidate))
                Look = ListTreeDragLook.Of(liveRows, block, picked, light);

            return Look;
        }

        // A key of the grab picks the candidate itself, with no pointer.
        public ListTreeDragLook? PickCandidate(ListTreeCandidate candidate)
        {
            if (block == null || light == null)
                return Look = null;

            if (!ReferenceEquals(candidate, Look?.Candidate))
                Look = ListTreeDragLook.Of(liveRows, block, candidate, light);

            return Look;
        }

        // The slot of the row itself: a drop there moves nothing.
        public bool IsAtItsOwnPlace() => Look is { } look && ReferenceEquals(look.Candidate.Slot.Target, Pressed);
    }
}
