// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Interaction;

namespace CMiX.UI.Controls.Number
{
    // The value drag of DragValue and SliderCMiX: the cursor wrap, the drag handle and the right press that cancels. One instance for each drag.
    internal sealed class DragNumeric : IModeTemporary
    {
        private readonly DragCursorWrap _wrap;
        private readonly IValueDrag? _handle;
        private readonly Action _endDragOfOwner;
        private PressEndsMode? _pressEnds;
        private bool _ended;

        private DragNumeric(DragCursorWrap wrap, IValueDrag? handle, Action endDragOfOwner)
        {
            _wrap = wrap;
            _handle = handle;
            _endDragOfOwner = endDragOfOwner;
        }

        // The positions are in the units of the visual. The captured element hides the cursor when the drag starts. A cancel calls endDragOfOwner.
        public static DragNumeric Start(Control owner, Visual visual, Point start, InputElement captured, Action endDragOfOwner)
        {
            var drag = new DragNumeric(new DragCursorWrap(visual, start, captured), InteractionHost.BeginDrag(owner.DataContext), endDragOfOwner);
            drag._pressEnds = PressEndsMode.StartTakingClick(owner, drag);
            return drag;
        }

        public bool IsInMode => !_ended;

        // The position of the pointer in the units of the visual, as if the cursor had never been moved by a wrap.
        public Point Position(PointerEventArgs e) => _wrap.Position(e);

        // Hides the cursor at once, before the drag start.
        public void HideCursor() => _wrap.HideCursor();

        // Ends the drag and keeps the value.
        public void CommitMode()
        {
            if (_ended)
                return;

            End();
            _handle?.Dispose();
        }

        // Ends the drag and puts back the value of the start.
        public void CancelMode()
        {
            if (_ended)
                return;

            End();
            _handle?.Cancel();
            _endDragOfOwner();
        }

        private void End()
        {
            _ended = true;
            _pressEnds?.Dispose();
            _pressEnds = null;
            _wrap.Dispose();
        }
    }
}
