// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;
using CMiX.Core.Networking.Workers;
using VL.Serialization.MessagePack;

namespace CMiX.Core.Networking
{
    // A process in the sync. It sends its own edits, applies the edits of the others, and joins from the snapshot.
    public class SyncPeer : ObservableObject, IMessageSender, IDisposable
    {
        private readonly ISyncTarget _target;
        private readonly Func<SyncOptions, ISyncStore> _storeFactory;
        private readonly OutgoingQueue _outgoing = new();
        private readonly SyncDispatcher _dispatcher = new();
        private readonly SyncState _state;
        private readonly string _peerId;
        private readonly MessageApplier _applier;
        private readonly PushPull _pushPull;
        // One Start, Stop or change of the compactor at a time.
        private readonly object _runGate = new();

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

        public ICommand PushCommand { get; }
        public ICommand PullCommand { get; }

        public Guid PeerID { get; } = Guid.NewGuid();
        public SyncOptions Options { get; private set; }
        public string Name => Options?.PeerName ?? string.Empty;
        public string Role => Options?.Role ?? string.Empty;

        // The Studio sets both. Engines neither compact nor list the other peers.
        public bool CompactionEnabled
        {
            get => _compactionEnabled;
            set
            {
                lock (_runGate)
                {
                    _compactionEnabled = value;
                    if (value)
                        CreateCompactor();
                    else
                        DisposeCompactor();
                }
            }
        }

        public bool ListPeersEnabled
        {
            get => _state.ListPeersEnabled;
            set => _state.ListPeersEnabled = value;
        }

        // Only a writer appends entries and pushes. Engines read and apply.
        public bool IsWriter
        {
            get => _state.IsWriter;
            set => _state.IsWriter = value;
        }

        // The time values of the sync. Start takes the set that its run uses.
        public SyncTimings Timings { get; set; } = SyncTimings.Default;

        // How long a value change waits before the compactor writes a new snapshot. Tests shorten it.
        public TimeSpan CompactionDelay
        {
            get => Timings.CompactionDelay;
            set => Timings = Timings with { CompactionDelay = value };
        }

        // How many entries one read returns, and one dispatched action applies. Set before Start.
        public int ReadBatch
        {
            get => Timings.ReadBatch;
            set => Timings = Timings with { ReadBatch = value };
        }

        // A follower that made no read for this long checks the gap first. Tests shorten it.
        public TimeSpan FollowerStalePause
        {
            get => Timings.StalePause;
            set => Timings = Timings with { StalePause = value };
        }

        public void SetDispatcher(Action<Action> dispatcher) => _dispatcher.Set(dispatcher);

        public bool IsConnected => _state.IsConnected;

        public bool IsJoined
        {
            get => _state.IsJoined;
            set => _state.IsJoined = value;
        }

        public string ErrorMessage
        {
            get => _state.ErrorMessage;
            set => _state.ErrorMessage = value;
        }

        public StreamPosition LastAppliedId => _state.LastAppliedId;
        public StreamPosition TailId => _state.TailId;
        public StreamPosition LastSentId => _state.LastSentId;
        public long SentMessages => _state.SentMessages;
        public long AppliedMessages => _state.AppliedMessages;
        public int PendingMessages => _state.PendingMessages;
        public ObservableCollection<PeerInfo> Peers => _state.Peers;
        public bool IsInSync => _state.IsInSync;
        public bool CanPull => _state.CanPull;
        public SyncPhase Phase => _state.Phase;
        public string Status => _state.Status;

        // Completes when the loops have returned and the store is disposed. Completed before the first Start.
        public Task Stopped => _stopped?.Task ?? Task.CompletedTask;

        public event EventHandler<MessageAppliedEventArgs> MessageApplied;
        public event EventHandler<MessageSentEventArgs> MessageSent;

        // Raised on the dispatcher thread after the target applied a snapshot.
        public event EventHandler SnapshotApplied;

        // Returns at once. A background task connects, joins when asked, and starts the loops.
        public void Start(SyncOptions options)
        {
            lock (_runGate)
            {
                // Stop first, then make the new run.
                Stop();
                Options = options.WithFallbacks();
                StartWith(SyncRun.AsWriter(_storeFactory(Options), Timings, new CancellationTokenSource(), _dispatcher));
            }
        }

        public void StartAndJoin(SyncOptions options)
        {
            lock (_runGate)
            {
                // Stop first, then make the new run.
                Stop();
                Options = options.WithFallbacks();
                StartWith(SyncRun.AsReader(_storeFactory(Options), Timings, new CancellationTokenSource(), _dispatcher));
            }
        }

        private void StartWith(SyncRun run)
        {
            run.Follower = new StreamFollower(run, _applier, _state);
            run.Watcher = new ConnectionWatcher(run, _state, _dispatcher, _pushPull);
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
            lock (_runGate)
                StopRun();
        }

        private void StopRun()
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
            run.End();
            Volatile.Write(ref _run, null);
            _state.IsStarted = false;
            _runTask = null;

            // The follower is read after the null write, so a start of it on the dispatcher is seen.
            var followerTask = run.Follower.Running;
            run.Follower.Cancel();
            SyncRun.Cancel(run.Cts);

            run.Watcher.Unsubscribe();

            _ = Task.Run(async () =>
            {
                try
                {
                    // Wait for the loops and the last compaction before the store closes, bounded by StopTimeout.
                    await Task.WhenAny(SyncRun.WaitForAsync(runTask, followerTask, compacting), Task.Delay(run.Timings.StopTimeout)).ConfigureAwait(false);

                    await run.Store.DisposeAsync().ConfigureAwait(false);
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

        // Returns when the run has ended.
        private async Task RunAsync(SyncRun run)
        {
            var ct = run.Cts.Token;
            Task outgoing = null;
            Task storeCheck = null;

            try
            {
                run.Watcher.Subscribe();
                await run.Step(run.Watcher.ConnectAsync()).ConfigureAwait(false);

                _state.IsAfterFirstConnect = true;
                await run.DispatchAsync(() =>
                {
                    _state.WasConnected = true;
                    _state.IsConnected = true;
                }).ConfigureAwait(false);

                outgoing = Task.Run(() => _outgoing.RunAsync(run.Store, run.Timings, id => OnSentAsync(run, id),
                    () => OnDrainedAsync(run), ct), ct);
                var storeCheckLoop = new StoreCheck(run, _state, _pushPull, _peerId, () => PeerInfoFields.Of(Name, Role, _state.LastAppliedId));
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

        private void OnMessageApplied(MessageAppliedEventArgs e)
        {
            MessageApplied?.Invoke(this, e);
            Volatile.Read(ref _run)?.Compactor?.OnMessage(e.Message);
        }

        public void SendMessage(IMessage message)
        {
            // A peer that is not the writer drops the message.
            if (message == null || !_state.IsWriter) return;

            _outgoing.Enqueue(MessagePackSerialization.Serialize(MessageEnvelope.Of(_peerId, message)));
            // Through the dispatcher, so this notification and the one after the append keep their order.
            _dispatcher.Dispatch(_state.NotifyPendingMessages);
            MessageSent?.Invoke(this, new MessageSentEventArgs(message));
            Volatile.Read(ref _run)?.Compactor?.OnMessage(message);
        }

        // The position first, the count after the entry left the queue. False when the run is over.
        private Task<bool> OnSentAsync(SyncRun run, StreamPosition id)
            => run.DispatchAsync(() =>
            {
                _state.SentMessages++;
                _state.LastSentId = id;
            });

        private Task OnDrainedAsync(SyncRun run)
            => run.DispatchAsync(_state.NotifyPendingMessages);
    }
}
