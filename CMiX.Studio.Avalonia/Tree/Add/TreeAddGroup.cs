// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Add;

// The id has the prefix group. Category is null when the items have different kinds. An item can hold a Group of its own.
// The Header is in the language of the application.
public sealed record TreeAddGroup(string Id, string Header, TreeCategory? Category, IReadOnlyList<TreeAdd> Items)
{
    // The search finds this name in every language.
    public string EnglishHeader { get; init; } = Header;

    // The items of a basic group come first in the Add panel, in their order. An item that holds a group opens it.
    // The groups inside another group are its categories: their items show in the list of the panel.
    public bool IsBasic { get; init; }

    // What the Add panel says when it opened the group and the group has no item.
    public string? EmptyText { get; init; }

    // The entries that add something, at every depth: the items without a Group, in order.
    public IEnumerable<TreeAdd> Leaves => Items.SelectMany(item => item.Group?.Leaves ?? [item]);
}
