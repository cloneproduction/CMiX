// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using System.Globalization;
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
        private readonly Func<SyncOptions, ISyncStore> _storeFactory;
        private readonly OutgoingQueue _outgoing = new();
        private readonly SyncDispatcher _dispatcher = new();
        private readonly SyncState _state;
        private readonly string _peerId;
        private readonly MessageApplier _applier;
        private readonly PushPull _pushPull;

        // The run of the last Start. Null after a Stop. A caller of an earlier run must change nothing.
        private SyncRun _run;
        private bool _compactionEnabled;
        private Task _runTask;
        // Stop completes it and does not null it.
        private TaskCompletionSource<bool> _stopped;

        public SyncPeer(ISyncTarget target, ControlMessenger messenger, Func<SyncOptions, ISyncStore> storeFactory)
        {
            _target = target;
            _storeFactory = storeFactory;
            _peerId = PeerID.ToString();
            _state = new SyncState(messenger, _outgoing);
            _state.PropertyChanged += (_, e) => OnPropertyChanged(e);
            _applier = new MessageApplier(target, _peerId, _state);
            _applier.MessageApplied += (_, e) => OnMessageApplied(e);
            _applier.SnapshotApplied += (_, e) => SnapshotApplied?.Invoke(this, e);
            _pushPull = new PushPull(target, _peerId, _outgoing, _applier, _dispatcher, _state);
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

        public void SetDispatcher(Action<Action> dispatcher) => _dispatcher.Set(dispatcher);

        // Returns at once. A background task connects, joins when asked, and starts the loops.
        public void Start(SyncOptions options)
        {
            // Stop first, then make the new run.
            Stop();
            Options = options.WithFallbacks();
            StartWith(SyncRun.AsWriter(_storeFactory(Options), Timings, new CancellationTokenSource(), _dispatcher));
        }

        public void StartAndJoin(SyncOptions options)
        {
            // Stop first, then make the new run.
            Stop();
            Options = options.WithFallbacks();
            StartWith(SyncRun.AsReader(_storeFactory(Options), Timings, new CancellationTokenSource(), _dispatcher));
        }

        private void StartWith(SyncRun run)
        {
            run.Follower = new StreamFollower(run, _applier, _state);
            // The run is set before the compactor. The run task starts with the run.
            Volatile.Write(ref _run, run);
            _state.IsStarted = true;
            CreateCompactor();
            _stopped = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _state.ClearConnectionFlags();
            OnPropertyChanged(nameof(Options));
            OnPropertyChanged(nameof(Name));
            OnPropertyChanged(nameof(Role));
            _state.NotifyPhase();

            _runTask = Task.Run(() => RunAsync(run), run.Cts.Token);
        }

        // Returns at once. Stopped completes when the loops have ended and the store is disposed.
        public void Stop()
        {
            // Read the run once, end it and null the field. Cancel the follower, then the run, then unsubscribe the store.
            var run = _run;
            if (run == null) return;

            var compactor = run.Compactor;
            DisposeCompactor();
            // The dispose blocks a new compaction, so this is the last one.
            var compacting = compactor?.Running ?? Task.CompletedTask;
            var runTask = _runTask;
            var stopped = _stopped;
            var store = run.Store;
            var stopTimeout = run.Timings.StopTimeout;
            run.End();
            Volatile.Write(ref _run, null);
            _state.IsStarted = false;
            _runTask = null;

            // The follower is read after the null write, so a start of it on the dispatcher is seen.
            var followerTask = run.Follower.Running;
            run.Follower.Cancel();
            SyncRun.Cancel(run.Cts);

            store.ConnectionChanged -= OnConnectionChanged;

            _ = Task.Run(async () =>
            {
                try
                {
                    // Wait for the loops and the last compaction before the store closes, bounded by StopTimeout.
                    await Task.WhenAny(SyncRun.WaitForAsync(runTask, followerTask, compacting), Task.Delay(stopTimeout)).ConfigureAwait(false);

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

            _state.ClearFlags();

            // The state reset goes through the dispatcher, after the queued writes of the loops. It does not wait.
            _dispatcher.Dispatch(_state.Reset);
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

                _state.IsAfterFirstConnect = true;
                await run.DispatchAsync(() =>
                {
                    _state.WasConnected = true;
                    _state.IsConnected = true;
                }).ConfigureAwait(false);

                outgoing = Task.Run(() => _outgoing.RunAsync(store, timings, id => OnSentAsync(run, id),
                    () => OnDrainedAsync(run), ct), ct);
                var storeCheckLoop = new StoreCheck(run, _state, _pushPull, _peerId, PeerFields);
                storeCheck = Task.Run(() => storeCheckLoop.RunAsync(ct), ct);

                await _pushPull.JoinOnFirstConnectAsync(run).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
                await run.DispatchAsync(() => _state.ErrorMessage = ex.Message).ConfigureAwait(false);
            }
            finally
            {
                await SyncRun.WaitForAsync(outgoing, storeCheck).ConfigureAwait(false);
            }
        }

        private IReadOnlyDictionary<string, string> PeerFields() => new Dictionary<string, string>
        {
            ["name"] = Name,
            ["role"] = Role,
            ["host"] = Environment.MachineName,
            ["lastAppliedId"] = _state.LastAppliedId.ToString(),
            [SyncProtocol.Field] = SyncProtocol.Version.ToString(CultureInfo.InvariantCulture)
        };

        private void OnMessageApplied(MessageAppliedEventArgs e)
        {
            MessageApplied?.Invoke(this, e);
            Volatile.Read(ref _run)?.Compactor?.OnMessage(e.Message);
        }

        private void CreateCompactor()
        {
            var run = _run;
            if (run == null || !_compactionEnabled || run.Compactor != null) return;

            run.Compactor = new SnapshotCompactor(_target, _state, new SnapshotWriter(run.Store, _peerId), _dispatcher, run.Timings);
        }

        private void DisposeCompactor()
        {
            var run = _run;
            if (run == null) return;

            var compactor = run.Compactor;
            run.Compactor = null;
            compactor?.Dispose();
        }
    }
}
