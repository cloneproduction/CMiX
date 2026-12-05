// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Entries;

namespace CMiX.Studio.Avalonia.Tree.Move
{
    // A legal slot with the tree as if the source were dropped on it. The place is the box of the moved entry.
    public sealed record TreeCandidate
    {
        private readonly TreeSnapshot live;
        private readonly TreeBlock block;
        private readonly TreeSizes sizes;
        private TreeSnapshot? snapshot;
        private TreeLayout? layout;

        public TreeCandidate(TreeSlot slot, TreePlace place, TreeSnapshot live, TreeBlock block, TreeSizes sizes)
        {
            Slot = slot;
            Place = place;
            this.live = live;
            this.block = block;
            this.sizes = sizes;
        }

        public TreeSlot Slot { get; }

        public TreePlace Place { get; init; }

        public TreeSnapshot Snapshot => snapshot ??= TreeMove.Of(live, block, Slot);

        public TreeLayout Layout => layout ??= TreeLayout.Of(Snapshot, sizes);

        // The live entry that gets the dropped entry, null at the root. Option E hides an empty list, so its card is the holder that the live tree shows.
        public TreeEntryKey? LiveHolderIn(IReadOnlyDictionary<TreeEntryKey, TreeEntry> liveEntries)
        {
            var parent = Place.Key.Parent;
            return parent == null || liveEntries.ContainsKey(parent) ? parent : Slot.ShownTarget;
        }
    }
}
