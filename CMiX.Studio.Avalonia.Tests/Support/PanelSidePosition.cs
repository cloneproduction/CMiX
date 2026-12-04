// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Tests.Support
{
    // The side of the window that a test opens a choice on. The value is the index of its area in AreaTree.Leaves.
    // The first leaf of the default tree is the Tempo area.
    public enum PanelSidePosition
    {
        Left = 1,
        Right = 2,
    }
}
