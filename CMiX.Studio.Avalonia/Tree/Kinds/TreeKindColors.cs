// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Media;

namespace CMiX.Studio.Avalonia.Tree.Kinds
{
    // The kind colours of an entry of the tree. The outline is the kind colour with alpha, over what is under it.
    // The inspected tints are opaque: the kind colour over the background of the tree.
    public sealed record TreeKindColors(
        Color DropOutline,
        Color Inspected,
        Color InspectedHover);
}
