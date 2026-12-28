// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree;

// Each view has its own hooks, so two views can show the same tree.
public sealed class TreeViewHooks
{
    public Func<bool> IsPointerOverTree { get; init; } = () => false;

    public Func<bool> IsTreeFocused { get; init; } = () => false;

    public Func<bool> IsTextBoxFocused { get; init; } = () => false;

    // True for the entries, and for each other control of the side panel of the view. False in a popup and with no focused control.
    public Func<bool> IsPanelFocused { get; init; } = () => false;

    public Action ToggleDragEntry { get; init; } = () => { };

    public Action CancelDrag { get; init; } = () => { };

    public Action<TreeNode?, Func<IReadOnlyList<TreeNode>>> CloseEntriesInView { get; init; } = (_, close) => close();

    public Action AddAtTarget { get; init; } = () => { };

    public Action OpenMenuAtTarget { get; init; } = () => { };

    public Action CollapseOthers { get; init; } = () => { };

    public Action FocusTree { get; init; } = () => { };

    public Action<TreeNode> RevealEntry { get; init; } = _ => { };

    public Action<TreeNode> StartGrab { get; init; } = _ => { };

    public Action<TreeNode> StartRename { get; init; } = _ => { };

    // The entries that the view shows, after its toggles and the search. Null when the view gives none.
    public Func<IReadOnlyList<TreeEntry>>? ShownEntries { get; init; }
}
