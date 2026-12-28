// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Add;

// One add of the open Add menu: its undo step, and the target row before the add. No target is the root stack.
public sealed record TreeAddStep(IUndoCommand Step, TreeNode? Target);
