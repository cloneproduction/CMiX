// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using CMiX.Studio.Avalonia.Tree.Entries;

namespace CMiX.Studio.Avalonia.Tree.Drag
{
    // The keys are entries of the live snapshot. Every entry that is not bright is dimmed.
    public sealed class TreeLight
    {
        public TreeLight(IReadOnlySet<TreeEntryKey> possibleTargets, IReadOnlySet<TreeEntryKey> brightEntries)
        {
            PossibleTargets = possibleTargets;
            BrightEntries = brightEntries;
        }

        public IReadOnlySet<TreeEntryKey> PossibleTargets { get; }

        public IReadOnlySet<TreeEntryKey> BrightEntries { get; }

        public bool IsBright(TreeEntryKey key) => BrightEntries.Contains(key);
    }
}
