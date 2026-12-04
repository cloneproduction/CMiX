// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Input;

namespace CMiX.UI.Values
{
    // The control that a DragGesture drags. The points and the moves are in the units of the area of the gesture.
    internal interface IDragTarget
    {
        // One move after the drag start, without the jump of the cursor wrap. The first move starts at the press point.
        void DragBy(global::Avalonia.Vector delta, KeyModifiers modifiers);

        // The release came before the drag start.
        void Click();

        // A right press cancelled the drag. The control puts back the value of the press.
        void Restore();

        // Where the cursor goes when a drag ends by a release or a cancel.
        Point CursorHome();

        // The gesture ended in any way. The control clears its state.
        void DragEnded();
    }
}
