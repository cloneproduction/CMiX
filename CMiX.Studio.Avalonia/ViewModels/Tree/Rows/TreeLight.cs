// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.ViewModels.Tree.Rows
{
    // The keys are rows of the live snapshot. Every row that is not bright is dimmed.
    public sealed class TreeLight
    {
        public TreeLight(IReadOnlySet<TreeRowKey> possibleTargets, IReadOnlySet<TreeRowKey> brightRows)
        {
            PossibleTargets = possibleTargets;
            BrightRows = brightRows;
        }

        public IReadOnlySet<TreeRowKey> PossibleTargets { get; }

        public IReadOnlySet<TreeRowKey> BrightRows { get; }

        public bool IsBright(TreeRowKey key) => BrightRows.Contains(key);
    }
}
