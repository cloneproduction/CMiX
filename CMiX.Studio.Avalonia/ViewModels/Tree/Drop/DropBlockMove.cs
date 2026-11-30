// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using CMiX.Studio.Avalonia.ViewModels.Tree.Nodes;

namespace CMiX.Studio.Avalonia.ViewModels.Tree.Drop
{
    // The refusal is null when every row of the block moved or was in its place already.
    public sealed record DropBlockMove(IReadOnlyList<TreeNode> MovedNodes, DropRefusal? Refusal);
}
