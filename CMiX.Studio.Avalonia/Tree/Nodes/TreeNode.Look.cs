// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Drop;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

// The look of the entry: the cursor and the drag.
public sealed partial class TreeNode
{
    [ObservableProperty]
    private bool isCursor;

    [ObservableProperty]
    private bool isInspected;

    // A blocked entry takes the kind but refuses the node by a rule. Its tooltip gives the reason.
    private bool hasDropTargetBelow;
    private string? dropBlockReason;

    public bool HasDropTargetBelow { get => hasDropTargetBelow; private set => SetProperty(ref hasDropTargetBelow, value); }

    public string? DropBlockReason
    {
        get => dropBlockReason;
        private set
        {
            if (SetProperty(ref dropBlockReason, value))
                OnPropertyChanged(nameof(Tooltip));
        }
    }

    // What the texture of the entry is for in its owner, for example "Map". Null for an entry of another kind of list.
    public string? Role => (List?.Group as TextureInputsGroup)?.Role;

    // The reason of a refused drop during a drag, else the role of the entry.
    public string? Tooltip => DropBlockReason ?? Role;

    internal void ShowDragLook(DragLook look)
    {
        HasDropTargetBelow = look.HasTargetBelow;
        DropBlockReason = look.BlockReason;
    }

    internal void ClearDragLook() => ShowDragLook(DragLook.None);
}
