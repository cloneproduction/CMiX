// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Media;

namespace CMiX.Studio.Avalonia.Themes
{
    // The kind colours of a row of the list tree. The outline is the kind colour with alpha, over what is under it.
    // The inspected tints are opaque: the kind colour over the background of the tree.
    public sealed record ListTreeKindColors(
        Color DropOutline,
        Color Inspected,
        Color InspectedHover);
}
