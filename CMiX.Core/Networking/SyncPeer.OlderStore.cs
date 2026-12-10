// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking
{
    public partial class SyncPeer
    {
        private const string OlderStoreTextOfWriter = "The data in Redis comes from an older CMiX. Push replaces it with the open project.";
        private const string OlderStoreTextOfReader = "The data in Redis comes from an older CMiX. The engine waits until the Studio pushes.";

        // True while the store holds an older protocol. The dispatcher writes it.
        private bool _isStoreOlder;

        private bool IsStoreOlder => Volatile.Read(ref _isStoreOlder);

        private string OlderStoreText
        {
            get
            {
                if (IsWriter) return OlderStoreTextOfWriter;

                return OlderStoreTextOfReader;
            }
        }

        // The peer leaves the joined state and shows why.
        private Task MarkStoreOlderAsync(SyncRun run) => DispatchCurrentAsync(run, () =>
        {
            Volatile.Write(ref _isStoreOlder, true);
            IsJoined = false;
            ErrorMessage = OlderStoreText;
            NotifyStoreOlder();
        });

        private Task LeaveOlderStoreAsync(SyncRun run, CancellationTokenSource followerCts)
        {
            Cancel(followerCts);
            return MarkStoreOlderAsync(run);
        }

        // Runs on the dispatcher thread. It clears ErrorMessage only when it still shows the older store.
        private void ClearStoreOlder()
        {
            if (!IsStoreOlder) return;

            Volatile.Write(ref _isStoreOlder, false);
            if (ErrorMessage == OlderStoreText)
                ErrorMessage = string.Empty;

            NotifyStoreOlder();
        }

        private void NotifyStoreOlder()
        {
            OnPropertyChanged(nameof(CanPull));
            OnPropertyChanged(nameof(Phase));
            OnPropertyChanged(nameof(Status));
        }

        // The engine joins when the store holds a snapshot of this version. The Studio checks the start.
        private Task JoinOrCheckAsync(SyncRun run)
        {
            if (run.AutoJoin) return AutoJoinAsync(run);

            return RunStartCheckAsync(run);
        }
    }
}
