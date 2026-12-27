// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Move;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The entry that shows the place of a drop in the snapshot of TreeMove. The tests compare its place with the counted place.
internal static class TreeMovePlaceEntry
{
    // The pressed entry of the block, or the marker of the new scene. Null when the move gives it no entry.
    public static TreeEntry? Of(TreeSnapshot moved, TreeMovePlan plan)
    {
        if (!plan.MakesAScene && !plan.Pressed.Stays)
            return plan.Pressed.Entry.Node is { } node ? moved.EntryOf(node) : null;

        // The marker has no node. The item that stays keeps its node on its own entry, so the new entry has none.
        var model = plan.MakesAScene ? plan.Members[0].Item : plan.Pressed.Item;
        var parent = moved.Root.Key.Equals(plan.Holder) ? null : plan.Holder;
        var key = new TreeEntryKey(model, plan.To, parent);
        return moved.AllEntries().FirstOrDefault(entry => entry.Key.Equals(key));
    }
}
