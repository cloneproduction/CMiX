// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Status;

namespace CMiX.Core.Networking
{
    public partial class SyncPeer
    {
        // Pull: adopt the store state, then follow the stream.
        public Task JoinAsync()
        {
            var run = Volatile.Read(ref _run);
            if (run == null) return Task.CompletedTask;

            return _pushPull.PullAsync(run);
        }

        // Push: publish the local state as the new store state, then follow the stream.
        public Task PushAsync() => _pushPull.PushAsync(Volatile.Read(ref _run));

        // Compares the local state with the store state. It reads only, and changes nothing.
        public async Task<StartCheck> CheckStartAsync()
        {
            var run = Volatile.Read(ref _run);
            if (run == null) return StartCheck.NotInSync;

            var result = await _pushPull.EvaluateStartAsync(run.Store).ConfigureAwait(false);
            return result.Check;
        }
    }
}
