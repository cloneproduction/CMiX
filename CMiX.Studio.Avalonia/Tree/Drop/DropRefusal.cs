// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later


using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Drop;

// The entry that the drop did not move, the place that it did not take, and why.
public sealed record DropRefusal(TreeNode Source, TreeNode Target, DropPosition Position, DropOutcome Outcome);
