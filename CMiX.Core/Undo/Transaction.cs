// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Undo
{
    // One action: one undo step and one message. Dispose ends it.
    public sealed class Transaction : IDisposable
    {
        private readonly IDisposable _hold;
        private readonly CaptureScope _capture;
        private bool _isDisposed;

        internal Transaction(IDisposable hold, CaptureScope capture)
        {
            _hold = hold;
            _capture = capture;
        }

        // Takes the changes back and records no step.
        public void Revert()
        {
            if (_isDisposed)
                return;
            _capture.Revert();
        }

        // The hold ends last: a change that the end of the capture causes joins the same message.
        public void Dispose()
        {
            if (_isDisposed)
                return;
            _isDisposed = true;

            try
            {
                _capture.Dispose();
            }
            finally
            {
                _hold.Dispose();
            }
        }
    }
}
