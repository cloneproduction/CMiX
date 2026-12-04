// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Undo;
using CMiX.UI.Drag;

namespace CMiX.Studio.Avalonia.ViewModels
{
    // The undo capture of one toggle stroke. Dispose makes one undo step. Revert undoes the stroke and leaves no step.
    public sealed class StrokeUndoScope : IStrokeScope
    {
        private readonly UndoManager.CaptureScope _capture;

        public StrokeUndoScope(UndoManager.CaptureScope capture)
        {
            _capture = capture;
        }

        public void Dispose() => _capture.Dispose();

        public void Revert() => _capture.Revert();
    }
}
