// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Move;

namespace CMiX.Studio.Avalonia.Tree.Drag
{
    // During a drag, the entries where the source can land and the entries next to it stay bright.
    public static class TreeBrightEntries
    {
        public static TreeLight Of(TreeLiveEntries live, TreeEntry source, IEnumerable<TreeCandidate> candidates)
        {
            var entries = live.ByKey;
            var targets = PossibleTargetsOf(entries, source, candidates);
            return new TreeLight(targets, BrightEntriesOf(entries, targets, source));
        }

        private static IReadOnlySet<TreeEntryKey> PossibleTargetsOf(
            IReadOnlyDictionary<TreeEntryKey, TreeEntry> entries, TreeEntry source, IEnumerable<TreeCandidate> candidates)
        {
            var targets = candidates.Select(candidate => candidate.LiveHolderIn(entries)).OfType<TreeEntryKey>().ToHashSet();
            if (source.Key.Parent is { } parent)
                targets.Add(parent);

            return targets;
        }

        private static IReadOnlySet<TreeEntryKey> BrightEntriesOf(
            IReadOnlyDictionary<TreeEntryKey, TreeEntry> entries, IReadOnlySet<TreeEntryKey> targets, TreeEntry source)
        {
            var bright = new HashSet<TreeEntryKey>(targets) { source.Key };
            bright.UnionWith(CardsOfLists(entries, targets));
            foreach (var target in targets)
                if (entries.TryGetValue(target, out var entry))
                    bright.UnionWith(entry.Children.Where(child => !child.IsGroup).Select(child => child.Key));

            return bright;
        }

        // The card that owns a target list stays bright, but its other lists do not.
        private static IEnumerable<TreeEntryKey> CardsOfLists(IReadOnlyDictionary<TreeEntryKey, TreeEntry> entries, IEnumerable<TreeEntryKey> targets) =>
            targets.Where(target => entries.TryGetValue(target, out var entry) && entry.IsGroup).Select(target => target.Parent).OfType<TreeEntryKey>();
    }
}
