// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Undo
{
    public readonly struct CaptureScope : IDisposable
    {
        private readonly UndoManager _owner;
        private readonly int _depth;

        internal CaptureScope(UndoManager owner, int depth)
        {
            _owner = owner;
            _depth = depth;
        }

        public void Revert() => _owner.RevertCaptureAt(_depth);

        public void Dispose() => _owner.EndCaptureAt(_depth);
    }
}
