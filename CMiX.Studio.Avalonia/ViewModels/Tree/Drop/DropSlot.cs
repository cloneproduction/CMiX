// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.ViewModels.Tree.Nodes;

namespace CMiX.Studio.Avalonia.ViewModels.Tree.Drop
{
    // A drop at the start slot moves nothing.
    public sealed record DropSlot(TreeNode Target, DropPosition Position, bool IsStart = false);
}
