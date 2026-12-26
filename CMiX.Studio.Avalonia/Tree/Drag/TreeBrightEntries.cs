// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Move;

namespace CMiX.Studio.Avalonia.Tree.Drag;

// During a drag, the entries where the source can land and the entries next to it stay bright.
public static class TreeBrightEntries
{
    public static TreeLight Of(TreeLiveEntries live, TreeEntry source, IEnumerable<TreeCandidate> candidates)
    {
        var entries = live.ByKey;
        var shown = candidates.ToArray();
        var targets = PossibleTargetsOf(entries, live.RootKey, source, shown);
        var lists = shown.Select(candidate => (object)candidate.Slot.ListPlace.List).ToHashSet(ReferenceEqualityComparer.Instance);
        if (source.List is { } own)
            lists.Add(own);
        return new TreeLight(targets, BrightEntriesOf(entries, targets, lists, source));
    }

    private static IReadOnlySet<TreeEntryKey> PossibleTargetsOf(
        IReadOnlyDictionary<TreeEntryKey, TreeEntry> entries, TreeEntryKey rootKey, TreeEntry source, IEnumerable<TreeCandidate> candidates)
    {
        // A top entry has no parent key: the root entry holds it.
        var targets = candidates.Select(candidate => candidate.LiveHolderIn(entries) ?? rootKey).ToHashSet();
        targets.Add(source.Key.Parent ?? rootKey);

        return targets;
    }

    private static IReadOnlySet<TreeEntryKey> BrightEntriesOf(
        IReadOnlyDictionary<TreeEntryKey, TreeEntry> entries, IReadOnlySet<TreeEntryKey> targets, IReadOnlySet<object> lists, TreeEntry source)
    {
        var bright = new HashSet<TreeEntryKey>(targets) { source.Key };

        // The rows of a target list stay bright, but the rows of its other lists do not.
        foreach (var target in targets)
            if (entries.TryGetValue(target, out var entry))
                bright.UnionWith(entry.Children.Where(child => child.List is { } list && lists.Contains(list)).Select(child => child.Key));

        // The owner of a target source row stays bright, but its other rows do not.
        foreach (var target in targets)
            if (entries.TryGetValue(target, out var entry) && entry.Node?.SourceOf is not null && target.Parent is { } owner)
                bright.Add(owner);

        return bright;
    }
}
