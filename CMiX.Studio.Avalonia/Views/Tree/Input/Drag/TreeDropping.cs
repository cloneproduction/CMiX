// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Threading.Tasks;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Views.Tree.Input.Drag
{
    // A drop of the tree that runs: the task of the move and the entries that the drop selects.
    internal sealed record TreeDropping(Task Drop, IReadOnlyList<TreeNode> Dropped);
}
