// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Move;

namespace CMiX.Studio.Avalonia.Tree.Rows
{
    // During a drag, the rows where the source can land and the rows next to it stay bright.
    public static class TreeBrightRows
    {
        public static TreeLight Of(TreeLiveRows live, TreeRow source, IEnumerable<TreeCandidate> candidates)
        {
            var rows = live.ByKey;
            var targets = PossibleTargetsOf(rows, source, candidates);
            return new TreeLight(targets, BrightRowsOf(rows, targets, source));
        }

        private static IReadOnlySet<TreeRowKey> PossibleTargetsOf(
            IReadOnlyDictionary<TreeRowKey, TreeRow> rows, TreeRow source, IEnumerable<TreeCandidate> candidates)
        {
            var targets = candidates.Select(candidate => candidate.LiveHolderIn(rows)).OfType<TreeRowKey>().ToHashSet();
            if (source.Key.Parent is { } parent)
                targets.Add(parent);

            return targets;
        }

        private static IReadOnlySet<TreeRowKey> BrightRowsOf(
            IReadOnlyDictionary<TreeRowKey, TreeRow> rows, IReadOnlySet<TreeRowKey> targets, TreeRow source)
        {
            var bright = new HashSet<TreeRowKey>(targets) { source.Key };
            bright.UnionWith(CardsOfLists(rows, targets));
            foreach (var target in targets)
                if (rows.TryGetValue(target, out var row))
                    bright.UnionWith(row.Children.Where(child => !child.IsGroup).Select(child => child.Key));

            return bright;
        }

        // The card that owns a target list stays bright, but its other lists do not.
        private static IEnumerable<TreeRowKey> CardsOfLists(IReadOnlyDictionary<TreeRowKey, TreeRow> rows, IEnumerable<TreeRowKey> targets) =>
            targets.Where(target => rows.TryGetValue(target, out var row) && row.IsGroup).Select(target => target.Parent).OfType<TreeRowKey>();
    }
}
