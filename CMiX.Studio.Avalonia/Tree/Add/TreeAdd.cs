// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Core.Compositing;
using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Add;

// Enabled is false for an entry that the node cannot take: it has no action and the Add panel shows it greyed.
// An entry with a Group has no Execute. A category is Enabled when one of its leaves is.
// The Header is in the language of the application.
public sealed record TreeAdd(string Id, string Header, Action? Execute, TreeCategory? Category, bool Enabled, TreeAddGroup? Group = null)
{
    // The search finds this name in every language. For an existing item it is the name in the project.
    public string EnglishHeader { get; init; } = Header;

    // The type of the item that the entry adds or shows. Null for a category.
    public Type? Type { get; init; }

    // A scene that holds the existing item. Null for a new item, and for an item that no scene holds.
    public Layer? Scene { get; init; }

    // An existing item goes only to the nearest scene.
    public bool IsExistingItem { get; init; }

    // The kinds of rows to select when the target cannot take the entry.
    public IReadOnlyList<TreeKind> Owners { get; init; } = [];

    // Execute adds at the default place. An entry that adds to the list of a button has no place in the tree.
    public TreeAddPlaces Places { get; init; } = TreeAddPlaces.None;
}
