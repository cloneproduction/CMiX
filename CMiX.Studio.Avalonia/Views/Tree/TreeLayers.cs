// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Views.Tree
{
    // The ZIndex of each layer of the tree, from the bottom. The background is the Background of the panel.
    public static class TreeLayers
    {
        // A card area is one step higher for each level of depth, so an inner area draws over its outer area.
        public const int CardArea = 1;
        public const int Entry = 1000;
        // The cursor entry draws over the entry above it, so its frame covers the shared line.
        public const int CursorEntry = 1001;
        public const int DropOutline = 1003;
        public const int DraggedEntry = 1004;
    }
}
