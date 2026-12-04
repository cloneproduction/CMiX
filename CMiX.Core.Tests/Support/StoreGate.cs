// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Tests.Support
{
    // Holds a store call of WrappingSyncStore until the test releases it.
    public sealed class StoreGate
    {
        private readonly TaskCompletionSource<bool> _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _passed = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public bool IsReached => _reached.Task.IsCompleted;

        public async Task Hold()
        {
            _reached.TrySetResult(true);
            await _release.Task;
            _passed.TrySetResult(true);
        }

        public void Release() => _release.SetResult(true);

        // Releases the held call, waits until the call goes on, and gives the peer one settle tick to act on its result.
        public async Task ReleaseAndSettleAsync()
        {
            Release();
            await _passed.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await SyncWaits.SettleAsync();
        }
    }
}
