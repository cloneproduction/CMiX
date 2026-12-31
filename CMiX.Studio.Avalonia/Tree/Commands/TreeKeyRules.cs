// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Tree.Drag;

namespace CMiX.Studio.Avalonia.Tree.Commands;

// The one condition of every tree key.
public sealed class TreeKeyRules
{
    private readonly TreeDragState drag;
    private readonly TreeViewSet views;

    public TreeKeyRules(TreeDragState drag, TreeViewSet views)
    {
        this.drag = drag;
        this.views = views;
    }

    // A key binding checks the command when the key is pressed, so this needs no change event.
    // A text box does not take Ctrl+R or the key down of Shift+D, so a focused text box blocks the keys.
    public bool CanRunTreeKey() => !drag.IsDragging && views.AllowsTreeKey();
}
