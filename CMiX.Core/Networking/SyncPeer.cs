// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;
using CMiX.Core.Networking.Workers;

namespace CMiX.Core.Networking
{
    // A process in the sync. It sends its own edits, applies the edits of the others, and joins from the snapshot.
    public partial class SyncPeer : ObservableObject, IMessageSender, IDisposable
    {
        private readonly ISyncTarget _target;
        private readonly ControlMessenger _messenger;
        private readonly Func<SyncOptions, ISyncStore> _storeFactory;
        private readonly OutgoingQueue _outgoing = new();
        private readonly SemaphoreSlim _joinLock = new(1, 1);
        private readonly string _peerId;
        // Only the dispatcher touches it.
        private readonly AppliedMemory _applied = new();

        // The run of the last Start. Null after a Stop. A caller of an earlier run must change nothing.
        private SyncRun _run;
        private SnapshotCompactor _compactor;
        private bool _compactionEnabled;
        private Task _runTask;
        // Stop completes it and does not null it.
        private TaskCompletionSource<bool> _stopped;
        private Action<Action> _dispatcher;
        private bool _wasConnected;
        private bool _afterFirstConnect;
        // True while the follower recovery runs. Read and written with Volatile.
        private bool _recovering;
        private SyncPhase? _activity;
        // True when the store holds a newer protocol. The dispatcher writes it. Stop clears it.
        private bool _updateNeeded;
        // The last store reason the peer showed. A clear must not wipe another message.
        private string _storeError = string.Empty;

        public SyncPeer(ISyncTarget target, ControlMessenger messenger, Func<SyncOptions, ISyncStore> storeFactory)
        {
            _target = target;
            _messenger = messenger;
            _storeFactory = storeFactory;
            _peerId = PeerID.ToString();
            _messenger.IsPeerGateClosed = true;
            Peers = new ObservableCollection<PeerInfo>();
            PushCommand = new AsyncRelayCommand(() => PushAsync());
            PullCommand = new AsyncRelayCommand(() => JoinAsync());
        }

        // The Studio sets both. Engines neither compact nor list the other peers.
        public bool CompactionEnabled
        {
            get => _compactionEnabled;
            set
            {
                _compactionEnabled = value;
                if (value)
                    CreateCompactor();
                else
                    DisposeCompactor();
            }
        }

        public void SetDispatcher(Action<Action> dispatcher) => _dispatcher = dispatcher;

        // Returns at once. A background task connects, joins when asked, and starts the loops.
        public void Start(SyncOptions options)
        {
            // Stop first, then make the new run.
            Stop();
            Options = options.WithFallbacks();
            StartWith(SyncRun.AsWriter(_storeFactory(Options), Timings, new CancellationTokenSource()));
        }

        public void StartAndJoin(SyncOptions options)
        {
            // Stop first, then make the new run.
            Stop();
            Options = options.WithFallbacks();
            StartWith(SyncRun.AsReader(_storeFactory(Options), Timings, new CancellationTokenSource()));
        }

        private void StartWith(SyncRun run)
        {
            // The run is set before the compactor. The run task starts with the run.
            Volatile.Write(ref _run, run);
            CreateCompactor();
            _stopped = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _wasConnected = false;
            _afterFirstConnect = false;
            _storeError = string.Empty;
            OnPropertyChanged(nameof(Options));
            OnPropertyChanged(nameof(Name));
            OnPropertyChanged(nameof(Role));
            OnPropertyChanged(nameof(Phase));
            OnPropertyChanged(nameof(Status));

            _runTask = Task.Run(() => RunAsync(run), run.Cts.Token);
        }

        // Returns at once. Stopped completes when the loops have ended and the store is disposed.
        public void Stop()
        {
            // Read the run once and null the field. Cancel the follower, then the run, then unsubscribe the store.
            var run = _run;
            if (run == null) return;

            var compactor = _compactor;
            DisposeCompactor();
            // The dispose blocks a new compaction, so this is the last one.
            var compacting = compactor?.Running ?? Task.CompletedTask;
            var runTask = _runTask;
            var stopped = _stopped;
            var store = run.Store;
            var stopTimeout = run.Timings.StopTimeout;
            Volatile.Write(ref _run, null);
            run.End();
            _runTask = null;

            // The follower trio is read after the null write, so a follower started on the dispatcher is seen.
            var followerTask = run.FollowerTask;
            Cancel(run.FollowerCts);
            Cancel(run.Cts);

            store.ConnectionChanged -= OnConnectionChanged;

            _ = Task.Run(async () =>
            {
                try
                {
                    // Wait for the loops and the last compaction before the store closes, bounded by StopTimeout.
                    await Task.WhenAny(WaitForAsync(runTask, followerTask, compacting), Task.Delay(stopTimeout)).ConfigureAwait(false);

                    await store.DisposeAsync().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex);
                }
                finally
                {
                    stopped?.TrySetResult(true);
                }
            });

            _activity = null;
            Volatile.Write(ref _updateNeeded, false);
            _wasConnected = false;
            _afterFirstConnect = false;
            _storeError = string.Empty;

            // The state reset goes through the dispatcher, after the queued writes of the loops. It does not wait.
            Dispatch(() =>
            {
                // A new store can restart its IDs, so the positions go back to zero.
                LastSentId = StreamPosition.Zero;
                LastAppliedId = StreamPosition.Zero;
                TailId = StreamPosition.Zero;
                IsConnected = false;
                IsJoined = false;
                ClearStoreOlder();
                Peers.Clear();
                OnPropertyChanged(nameof(Phase));
                OnPropertyChanged(nameof(Status));
            });
        }

        public void Dispose() => Stop();

        // Returns when the run has ended.
        private async Task RunAsync(SyncRun run)
        {
            var store = run.Store;
            var timings = run.Timings;
            var ct = run.Cts.Token;
            Task outgoing = null;
            Task storeCheck = null;

            try
            {
                store.ConnectionChanged += OnConnectionChanged;
                await run.Step(WaitForConnectionAsync(store, timings, ct)).ConfigureAwait(false);

                _afterFirstConnect = true;
                await DispatchCurrentAsync(run, () =>
                {
                    _wasConnected = true;
                    IsConnected = true;
                }).ConfigureAwait(false);

                outgoing = Task.Run(() => _outgoing.RunAsync(store, timings, id => OnSentAsync(run, id),
                    () => OnDrainedAsync(run), ct), ct);
                var storeCheckLoop = new StoreCheck(store, _peerId, PeerFields, () => ListPeersEnabled,
                    () => LastAppliedId, result => OnStoreCheckedAsync(run, result), timings);
                storeCheck = Task.Run(() => storeCheckLoop.RunAsync(ct), ct);

                await OnConnectedAsync(run).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
                await DispatchCurrentAsync(run, () => ErrorMessage = ex.Message).ConfigureAwait(false);
            }
            finally
            {
                await WaitForAsync(outgoing, storeCheck).ConfigureAwait(false);
            }
        }

        // Waits for the tasks of a run. A cancelled task is the normal end here.
        private static async Task WaitForAsync(params Task[] tasks)
        {
            foreach (var task in tasks)
            {
                if (task == null) continue;

                try
                {
                    await task.ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex);
                }
            }
        }

        // False after a Stop or after a newer Start. Then the caller is of an earlier run.
        private bool IsCurrent(SyncRun run) => ReferenceEquals(Volatile.Read(ref _run), run);

        // Checks the run inside the dispatched action, on the dispatcher thread. Returns false when it did nothing.
        private Task<bool> DispatchCurrentAsync(SyncRun run, Action action) => DispatchAsync(() =>
        {
            if (!IsCurrent(run)) return false;

            action();
            return true;
        });

        // A source that another task disposed is already cancelled.
        private static void Cancel(CancellationTokenSource cts)
        {
            try
            {
                cts?.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
        }

        private Task SetActivityAsync(SyncPhase? activity) => DispatchAsync(() =>
        {
            _activity = activity;
            OnPropertyChanged(nameof(Phase));
            OnPropertyChanged(nameof(Status));
        });

        private bool UpdateNeeded => Volatile.Read(ref _updateNeeded);

        private Task MarkUpdateNeededAsync(SyncRun run) => DispatchCurrentAsync(run, MarkUpdateNeeded);

        // A joined peer stops its follower and leaves the joined state, so it reads and appends nothing in the newer stream.
        private Task LeaveForUpdateAsync(SyncRun run, CancellationTokenSource followerCts)
        {
            Cancel(followerCts);
            return DispatchCurrentAsync(run, () =>
            {
                IsJoined = false;
                MarkUpdateNeeded();
            });
        }

        private void MarkUpdateNeeded()
        {
            ClearStoreOlder();
            Volatile.Write(ref _updateNeeded, true);
            OnPropertyChanged(nameof(Phase));
            OnPropertyChanged(nameof(Status));
        }

        private void CreateCompactor()
        {
            var run = _run;
            if (_compactor != null || !_compactionEnabled || run == null) return;

            _compactor = new SnapshotCompactor(this, _target, run.Store, action => DispatchAsync(action), run.Timings);
        }

        private void DisposeCompactor()
        {
            var compactor = _compactor;
            _compactor = null;
            compactor?.Dispose();
        }

        private void Dispatch(Action action)
        {
            if (_dispatcher != null)
                _dispatcher(action);
            else
                action();
        }

        private Task DispatchAsync(Action action) => DispatchAsync(() =>
        {
            action();
            return true;
        });

        private Task<T> DispatchAsync<T>(Func<T> func)
        {
            if (_dispatcher == null)
                return Task.FromResult(func());

            var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            _dispatcher(() =>
            {
                try
                {
                    completion.SetResult(func());
                }
                catch (Exception ex)
                {
                    completion.SetException(ex);
                }
            });
            return completion.Task;
        }
    }
}
