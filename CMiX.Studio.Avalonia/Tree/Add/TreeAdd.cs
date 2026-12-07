// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Add
{
    // Enabled is false for an entry that the node cannot take: it has no action and the Add panel shows it greyed.
    // An entry with a Group opens its group beside it. It has no Execute, and it is Enabled when one of its leaves is.
    public sealed record TreeAdd(string Id, string Header, Action? Execute, TreeCategory? Category, bool Enabled, TreeAddGroup? Group = null);
}
