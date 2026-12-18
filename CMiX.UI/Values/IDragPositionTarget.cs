// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Input;

namespace CMiX.UI.Values
{
    // The control that a DragGesture started with the cursor drags. It gets the positions of the pointer, not the moves.
    internal interface IDragPositionTarget : IDragTarget
    {
        // One position after the drag start, in the units of the area of the gesture.
        void DragTo(Point position, KeyModifiers modifiers);
    }
}
