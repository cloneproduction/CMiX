// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Concurrent;
using CMiX.Core.Compositing;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Core.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking
{
    // Joined peers whose store loses its state: they keep their project, and the user pushes or pulls. The store is in memory.
    public sealed class SyncPeerNotInSyncTests : IDisposable
    {
        private const int CompositionCount = 4;
        // Above every position of the store that was there first.
        private const long LaterClock = 2000000;

        private readonly InMemorySyncStore _inner = new(1000000);
        private readonly InMemorySyncStore _older = new();
        private readonly ProjectModel _olderModel = ModelWithOneComposition();
        private readonly WrappingSyncStore _store;
        private readonly Project _project;
        private readonly UndoManager _undo;
        private readonly ISyncTarget _target;
        private readonly SyncPeer _studio;
        private Project _wall;
        private SyncPeer _engine;

        public SyncPeerNotInSyncTests()
        {
            var provider = TestServiceProviderFactory.Create();
            _project = provider.GetRequiredService<Project>();
            _undo = provider.GetRequiredService<UndoManager>();
            var messenger = provider.GetRequiredService<ControlMessenger>();
            _store = new WrappingSyncStore(_inner);
            _target = provider.GetRequiredService<ISyncTarget>();
            _studio = CreatePeer(_target, _store, messenger);
            messenger.Register(_studio);
        }

        public void Dispose()
        {
            _studio.Dispose();
            _engine?.Dispose();
        }

        [Fact]
        public async Task StoreCheck_OnAStoreWithOlderData_KeepsTheProjectAndTheUndoSteps()
        {
            await StartWithCompositionsAsync();
            var hash = ProjectStateHash.Compute(_project);

            await ReplaceWithOlderDataAsync();
            await WaitForNotInSyncAsync();
            await SettleAsync();

            AssertProjectIsKept(hash);
            Assert.Single(_older.Entries);
        }

        [Fact]
        public async Task Reconnect_OnAStreamTrimmedPastThePosition_KeepsTheProjectAndTheUndoSteps()
        {
            await StartWithCompositionsAsync();
            var hash = ProjectStateHash.Compute(_project);

            _store.SetFail(true);
            await WaitUntilAsync(() => !_studio.IsConnected && _store.FailedReads > 0);
            await WriteTrimmedGapAsync(_inner, _olderModel);
            _store.SetFail(false);
            await WaitForNotInSyncAsync();
            await SettleAsync();

            AssertProjectIsKept(hash);
            Assert.Single(_inner.Entries);
        }

        [Fact]
        public async Task Reconnect_OnAStoreWithOlderDataAfterAnEditInTheOutage_SendsNothingAndIsNotInSync()
        {
            await StartWithCompositionsAsync();
            _store.SetFail(true);
            await WaitUntilAsync(() => !_studio.IsConnected);
            _project.CompositionManager.AddItem(typeof(Composition));
            await ReplaceWithOlderDataAsync();
            var phases = new ConcurrentQueue<SyncPhase>();
            _studio.PropertyChanged += (_, _) => phases.Enqueue(_studio.Phase);

            _store.SetFail(false);
            await WaitForNotInSyncAsync();
            await SettleAsync();

            Assert.DoesNotContain(SyncPhase.Connected, phases);
            Assert.Single(_older.Entries);
            Assert.False(_studio.IsJoined);
            Assert.Equal(CompositionCount + 1, _project.CompositionManager.ManagerData.Items.Count);
        }

        [Fact]
        public async Task Reconnect_OnTheSameStoreAfterAnEditInTheOutage_SendsTheEdit()
        {
            await StartWithCompositionsAsync();
            var sent = _studio.LastSentId;
            _store.SetFail(true);
            await WaitUntilAsync(() => !_studio.IsConnected);
            _project.CompositionManager.AddItem(typeof(Composition));
            Assert.Equal(1, _studio.PendingMessages);

            _store.SetFail(false);
            await WaitUntilAsync(() => _studio.PendingMessages == 0 && _studio.IsInSync, detail: () => $"status={_studio.Status}");

            Assert.True(_studio.LastSentId > sent);
            Assert.Equal(SyncPhase.Connected, _studio.Phase);
        }

        [Fact]
        public async Task Push_AfterTheStoreGotOlderData_GivesTheEngineTheProject()
        {
            await StartWithCompositionsAsync();
            var hash = ProjectStateHash.Compute(_project);
            await ReplaceWithOlderDataAsync();
            await WaitForNotInSyncAsync();
            var target = new RecordingSyncTarget();
            using var engine = CreatePeer(target, _older, isWriter: false);
            engine.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => engine.IsJoined);

            await _studio.PushAsync();

            Assert.True(_studio.IsJoined);
            await WaitUntilAsync(() => ProjectStateHash.Compute(target.Model) == hash, detail: () => $"engine={engine.Status}");
            await WaitUntilAsync(() => _studio.IsInSync && _studio.Phase == SyncPhase.Connected, detail: () => $"status={_studio.Status}");
            AssertProject(hash);
        }

        [Fact]
        public async Task Pull_AfterTheStoreGotOlderData_LoadsTheProjectOfTheStore()
        {
            await StartWithCompositionsAsync();
            await ReplaceWithOlderDataAsync();
            await WaitForNotInSyncAsync();
            Assert.Equal(CompositionCount, _project.CompositionManager.ManagerData.Items.Count);

            await _studio.JoinAsync();

            Assert.True(_studio.IsJoined);
            Assert.Equal(ProjectStateHash.Compute(_olderModel), ProjectStateHash.Compute(_project));
            await WaitUntilAsync(() => _studio.IsInSync && _studio.Phase == SyncPhase.Connected, detail: () => $"status={_studio.Status}");
        }

        [Fact]
        public async Task Pull_AfterAPushWithALostAnswer_LoadsThePushedProject()
        {
            await StartWithAnEngineAsync();
            // The load sends no message, so only the push carries this project.
            _target.ApplySnapshot(_olderModel);
            var hash = ProjectStateHash.Compute(_project);
            _store.AfterAppend = () => throw new TimeoutException("The answer is lost.");
            await _studio.PushAsync();
            _store.AfterAppend = null;
            Assert.Equal(SyncPhase.NotInSync, _studio.Phase);
            await WaitUntilAsync(() => ProjectStateHash.Compute(_wall) == hash, detail: () => $"engine={_engine.Status}");
            var entries = _inner.Entries.Count;

            await _studio.JoinAsync();
            await SettleAsync();

            Assert.True(_studio.IsJoined);
            Assert.Equal(hash, ProjectStateHash.Compute(_project));
            Assert.Equal(hash, ProjectStateHash.Compute(_wall));
            Assert.Equal(entries, _inner.Entries.Count);
        }

        [Fact]
        public async Task Pull_OfAnOlderSaveWithALaterOwnEdit_HoldsTheEdit()
        {
            await StartWithCompositionsAsync();
            var first = _project.CompositionManager.ManagerData.Items[0].ID;
            // The save ends after the first edit.
            await _older.ConnectAsync(default);
            var pushed = await _older.AppendAsync(_inner.Entries[0].Envelope);
            await _older.WriteSnapshotAsync((await _inner.ReadSnapshotAsync()) with { StreamId = pushed });
            await _older.AppendAsync(_inner.Entries[1].Envelope);
            _store.Replace(_older);
            await WaitForNotInSyncAsync();

            await _studio.JoinAsync();
            await SettleAsync();

            Assert.True(_studio.IsJoined);
            Assert.Equal(first, Assert.Single(_project.CompositionManager.ManagerData.Items).ID);
            Assert.Equal(_studio.LastSentId, Assert.Single(_older.Entries).Id);
        }

        [Fact]
        public async Task Pull_OfAnOwnMoveWithoutASnapshot_KeepsTheProject()
        {
            await StartWithCompositionsAsync();
            var sent = _studio.LastSentId;
            _project.CompositionManager.MoveItem(0, CompositionCount - 1);
            await WaitUntilAsync(() => _studio.LastSentId > sent && _studio.PendingMessages == 0, detail: () => $"status={_studio.Status}");
            var hash = ProjectStateHash.Compute(_project);
            var move = _studio.LastSentId;
            await _inner.TrimAsync(move, move);
            await FailAPushAsync();
            _inner.ClearSnapshot();

            await _studio.JoinAsync();

            Assert.True(_studio.IsJoined);
            Assert.Equal(move, _studio.LastAppliedId);
            Assert.Equal(hash, ProjectStateHash.Compute(_project));
        }

        [Fact]
        public async Task Push_ThatFailedBeforeTheStoreGotOlderData_IsRepeated()
        {
            await StartWithCompositionsAsync();
            var hash = ProjectStateHash.Compute(_project);

            _store.SetFail(true);
            await WaitUntilAsync(() => !_studio.IsConnected);
            await _studio.PushAsync();
            await ReplaceWithOlderDataAsync();

            // The calls work again before the reconnect, so the store check sees the older data first.
            _store.Fail = false;
            await WaitForStoreChecksAsync(4);
            Assert.True(_studio.IsJoined);

            _store.SetFail(false);
            await WaitUntilAsync(() => _older.Entries.Count == 1 && _studio.IsInSync && _older.Entries[0].Id == _studio.LastSentId,
                detail: () => $"status={_studio.Status}");

            AssertProject(hash);
            var snapshot = await _older.ReadSnapshotAsync();
            Assert.Equal(hash, ProjectStateHash.Compute(ModelOf(snapshot)));
        }

        [Fact]
        public async Task StoreCheck_OnAStoreWithAnOlderProtocol_ShowsOlderStoreAndAppendsNothing()
        {
            await StartWithCompositionsAsync();
            var hash = ProjectStateHash.Compute(_project);

            await WriteEntryAndSnapshotAsync(_older, _olderModel, SyncProtocol.Version - 1);
            _store.Replace(_older);
            await WaitUntilAsync(() => _studio.Phase == SyncPhase.OlderStore, detail: () => $"status={_studio.Status}");
            _studio.SendMessage(new MessageOnClick(Guid.NewGuid()));
            await SettleAsync();

            AssertProjectIsKept(hash);
            Assert.Equal(1, _studio.PendingMessages);
            Assert.Single(_older.Entries);
        }

        [Fact]
        public async Task Append_InFlightDuringARestartOnOlderData_IsRefused()
        {
            await StartWithCompositionsAsync();
            var gate = new StoreGate();
            _store.BeforeAppend = gate.Hold;
            _project.CompositionManager.AddItem(typeof(Composition));
            await WaitUntilAsync(() => gate.IsReached);
            _store.BeforeAppend = null;

            await RestartOnOlderDataAsync(gate);
            await WaitForNotInSyncAsync();
            await SettleAsync();

            Assert.False(_studio.IsJoined);
            Assert.Single(_older.Entries);
        }

        [Fact]
        public async Task Compaction_InFlightDuringARestartOnOlderData_KeepsTheOldSave()
        {
            _studio.CompactionEnabled = true;
            await StartWithCompositionsAsync();
            await SettleAsync();
            var gate = new StoreGate();
            _store.BeforeWriteSnapshot = gate.Hold;
            _project.CompositionManager.AddItem(typeof(Composition));
            await WaitUntilAsync(() => gate.IsReached);
            _store.BeforeWriteSnapshot = null;

            await RestartOnOlderDataAsync(gate);
            await WaitForNotInSyncAsync();
            await SettleAsync();

            await AssertTheOldSaveIsKeptAsync();
        }

        [Fact]
        public async Task StoreCheck_OnOlderDataWithoutASnapshot_WritesNone()
        {
            _studio.CompactionEnabled = true;
            await StartWithCompositionsAsync();
            await SettleAsync();
            var writes = _store.WriteSnapshotCalls;

            await _older.ConnectAsync(default);
            await _older.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            _store.Replace(_older);
            await WaitForNotInSyncAsync();
            await SettleAsync();

            Assert.Equal(writes, _store.WriteSnapshotCalls);
            Assert.Null(await _older.ReadSnapshotAsync());
        }

        [Fact]
        public async Task Push_WhoseSnapshotIsRefused_IsNotInSync()
        {
            await StartWithCompositionsAsync();
            var gate = new StoreGate();
            _store.BeforeWriteSnapshot = gate.Hold;
            var push = _studio.PushAsync();
            await WaitUntilAsync(() => gate.IsReached);
            _store.BeforeWriteSnapshot = null;

            await ReplaceWithOlderDataAsync();
            gate.Release();
            await push;

            Assert.Equal(SyncPhase.NotInSync, _studio.Phase);
            await AssertTheOldSaveIsKeptAsync();
        }

        [Fact]
        public async Task StartCheck_OnAnEqualStoreAfterAnUndo_SendsNoOldEdit()
        {
            await StartWithCompositionsAsync();
            await WriteEntryAndSnapshotAsync(_older, (ProjectModel)_project.ToModel());
            _store.SetFail(true);
            await WaitUntilAsync(() => !_studio.IsConnected);
            _project.CompositionManager.AddItem(typeof(Composition));
            _store.Replace(_older);
            _store.SetFail(false);
            await WaitForNotInSyncAsync();

            _undo.Undo();
            _store.SetFail(true);
            await WaitUntilAsync(() => !_studio.IsConnected);
            _store.SetFail(false);
            await WaitUntilAsync(() => _studio.IsJoined, detail: () => $"status={_studio.Status}");
            await WaitUntilAsync(() => _studio.PendingMessages == 0, detail: () => $"status={_studio.Status}");
            await SettleAsync();

            Assert.Single(_older.Entries);
            Assert.Equal(CompositionCount, _project.CompositionManager.ManagerData.Items.Count);
        }

        [Fact]
        public async Task StoreCheck_OfAnEngineOnOlderData_KeepsItsProject()
        {
            await StartWithAnEngineAsync();
            var hash = ProjectStateHash.Compute(_project);

            await RestartBothOnOlderDataAsync();
            Assert.Equal(hash, ProjectStateHash.Compute(_wall));

            _store.SetFail(true);
            await WaitUntilAsync(() => !_engine.IsConnected);
            _store.SetFail(false);
            await WaitUntilAsync(() => _engine.IsConnected);
            await WaitForStoreChecksAsync(4);

            Assert.Equal(SyncPhase.NotInSync, _engine.Phase);
            Assert.Equal(hash, ProjectStateHash.Compute(_wall));
        }

        [Fact]
        public async Task Push_OverOlderData_ReachesTheEngine()
        {
            await StartWithAnEngineAsync();
            var hash = ProjectStateHash.Compute(_project);
            await RestartBothOnOlderDataAsync();
            _older.SetClock(LaterClock);

            await _studio.PushAsync();

            await WaitForTheWallAsync();
            Assert.Equal(hash, ProjectStateHash.Compute(_wall));
            _project.CompositionManager.AddItem(typeof(Composition));
            await WaitForTheWallAsync();
        }

        [Fact]
        public async Task Pull_OfOlderData_ReachesTheEngine()
        {
            await StartWithAnEngineAsync();
            await RestartBothOnOlderDataAsync();
            _older.SetClock(LaterClock);

            await _studio.JoinAsync();

            await WaitForTheWallAsync();
            Assert.Equal(ProjectStateHash.Compute(_olderModel), ProjectStateHash.Compute(_wall));
            await AssertOnePushAndNoMoreAsync();
        }

        // The push of the pull gives no tail above the position of the engine, so the store check pushes one time more.
        [Fact]
        public async Task Pull_OfOlderDataWithAClockThatWentBack_PushesOnceMore()
        {
            await StartWithAnEngineAsync();
            await RestartBothOnOlderDataAsync();
            var sent = _studio.SentMessages;

            await _studio.JoinAsync();

            await WaitUntilAsync(() => _studio.SentMessages == sent + 2, detail: () => $"status={_studio.Status}");
            await AssertOnePushAndNoMoreAsync();
        }

        [Fact]
        public async Task Pull_OfOlderData_PushesOnce()
        {
            await StartWithAnEngineAsync();
            await RestartBothOnOlderDataAsync();
            _older.SetClock(LaterClock);
            var sent = _studio.SentMessages;

            await _studio.JoinAsync();

            Assert.Equal(sent + 1, _studio.SentMessages);
            await WaitForTheWallAsync();
            await AssertOnePushAndNoMoreAsync();
            Assert.Equal(sent + 1, _studio.SentMessages);
        }

        [Fact]
        public async Task Pull_OfNewerData_PushesNothing()
        {
            await StartWithCompositionsAsync();
            await FailAPushAsync();
            await _inner.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            var sent = _studio.SentMessages;
            var entries = _inner.Entries.Count;

            await _studio.JoinAsync();
            await SettleAsync();

            Assert.True(_studio.IsJoined);
            Assert.Equal(sent, _studio.SentMessages);
            Assert.Equal(entries, _inner.Entries.Count);
        }

        [Fact]
        public async Task Pull_AfterAnAutomaticPushThatFailed_ReachesTheEngine()
        {
            await StartWithAnEngineAsync();
            await RestartBothOnOlderDataAsync();
            _older.SetClock(LaterClock);
            await FailThePushOfAPullAsync();

            await _studio.JoinAsync();

            Assert.True(_studio.IsJoined);
            Assert.Empty(_studio.ErrorMessage);
            await WaitForTheWallAsync();
            Assert.Equal(ProjectStateHash.Compute(_olderModel), ProjectStateHash.Compute(_wall));
        }

        [Fact]
        public async Task Reconnect_AfterAnAutomaticPushThatFailed_ReachesTheEngine()
        {
            await StartWithAnEngineAsync();
            await RestartBothOnOlderDataAsync();
            _older.SetClock(LaterClock);
            await FailThePushOfAPullAsync();
            var sent = _studio.SentMessages;

            _store.SetFail(true);
            await WaitUntilAsync(() => !_studio.IsConnected);
            _store.SetFail(false);
            await WaitUntilAsync(() => _studio.IsJoined, detail: () => $"status={_studio.Status}");

            Assert.Equal(sent + 1, _studio.SentMessages);
            await WaitForTheWallAsync();
            Assert.Equal(ProjectStateHash.Compute(_olderModel), ProjectStateHash.Compute(_wall));
        }

        // The engine is away from before the restart until after the edit.
        [Fact]
        public async Task Edit_RightAfterAPullOfOlderData_ReachesAnEngineThatWasAway()
        {
            var engineStore = new WrappingSyncStore(_inner);
            await StartWithAnEngineAsync(engineStore);
            engineStore.SetFail(true);
            _store.SetFail(true);
            await WaitUntilAsync(() => !_studio.IsConnected && !_engine.IsConnected);
            await ReplaceWithOlderDataAsync();
            engineStore.Replace(_older);
            _store.SetFail(false);
            await WaitForNotInSyncAsync();
            _older.SetClock(LaterClock);

            await _studio.JoinAsync();
            _project.CompositionManager.AddItem(typeof(Composition));
            await WaitUntilAsync(() => _studio.PendingMessages == 0, detail: () => $"status={_studio.Status}");
            engineStore.SetFail(false);

            await WaitForTheWallAsync();
            Assert.Equal(2, _wall.CompositionManager.ManagerData.Items.Count);
        }

        [Fact]
        public async Task Edit_RightAfterAPullOfOlderData_ReachesTheEngine()
        {
            await StartWithAnEngineAsync();
            await RestartBothOnOlderDataAsync();
            _older.SetClock(LaterClock);

            await _studio.JoinAsync();
            _project.CompositionManager.AddItem(typeof(Composition));

            await WaitForTheWallAsync();
            Assert.Equal(2, _wall.CompositionManager.ManagerData.Items.Count);
        }

        [Fact]
        public async Task Push_OverDataOfAnOlderProtocol_ReachesTheEngine()
        {
            await StartWithAnEngineAsync();
            var hash = ProjectStateHash.Compute(_project);
            await WriteEntryAndSnapshotAsync(_older, _olderModel, SyncProtocol.Version - 1);
            _older.SetClock(LaterClock);
            _store.Replace(_older);
            await WaitUntilAsync(() => _studio.Phase == SyncPhase.OlderStore && _engine.Phase == SyncPhase.OlderStore, detail: () => $"studio={_studio.Status} engine={_engine.Status}");
            Assert.Equal(hash, ProjectStateHash.Compute(_wall));

            await _studio.PushAsync();

            await WaitForTheWallAsync();
            Assert.Equal(hash, ProjectStateHash.Compute(_wall));
        }

        // The engine applies the edits while the Studio holds a tail that it read before them.
        [Fact]
        public async Task StoreCheck_WithHealthyEngines_PushesNothing()
        {
            _studio.ListPeersEnabled = true;
            await StartWithCompositionsAsync();
            var entries = _inner.Entries.Count;
            using var engine = CreatePeer(new RecordingSyncTarget(), _inner, isWriter: false);
            engine.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => engine.IsInSync);

            const int rounds = 5;
            const int edits = 50;
            for (var i = 0; i < rounds; i++)
            {
                var gate = new StoreGate();
                _store.AfterReadTail = gate.Hold;
                await WaitUntilAsync(() => gate.IsReached);
                _store.AfterReadTail = null;

                for (var j = 0; j < edits; j++)
                    _studio.SendMessage(new MessageOnClick(Guid.NewGuid()));
                await WaitUntilAsync(() => _studio.PendingMessages == 0 && engine.LastAppliedId == _studio.LastSentId, detail: () => $"engine={engine.Status}");
                await SettleAsync();
                await gate.ReleaseAndSettleAsync();
            }

            Assert.Equal(entries + rounds * edits, _inner.Entries.Count);
            Assert.Equal(SyncPhase.Connected, _studio.Phase);
        }

        // The engine and the Studio use the same store, so both see the same restart.
        private Task StartWithAnEngineAsync() => StartWithAnEngineAsync(_store);

        private async Task StartWithAnEngineAsync(ISyncStore engineStore)
        {
            _studio.ListPeersEnabled = true;
            await StartWithCompositionsAsync();

            var provider = TestServiceProviderFactory.Create();
            _wall = provider.GetRequiredService<Project>();
            _engine = CreatePeer(provider.GetRequiredService<ISyncTarget>(), engineStore, isWriter: false);
            _engine.StartAndJoin(Options("Engine"));
            await WaitForTheWallAsync();
        }

        private async Task RestartBothOnOlderDataAsync()
        {
            _store.SetFail(true);
            await WaitUntilAsync(() => !_studio.IsConnected && !_engine.IsConnected);
            await ReplaceWithOlderDataAsync();
            _store.SetFail(false);
            await WaitForNotInSyncAsync();
            await WaitUntilAsync(() => _engine.Phase == SyncPhase.NotInSync, detail: () => $"engine={_engine.Status}");
        }

        private Task WaitForTheWallAsync()
            => WaitUntilAsync(() => _engine.IsInSync && _studio.PendingMessages == 0 && _engine.LastAppliedId == _studio.LastAppliedId
                    && ProjectStateHash.Compute(_wall) == ProjectStateHash.Compute(_project),
                detail: () => $"studio={_studio.Status} engine={_engine.Status}");

        // A push trims the stream to its own entry.
        private async Task AssertOnePushAndNoMoreAsync()
        {
            var pushed = Assert.Single(_older.Entries);
            await WaitForStoreChecksAsync(10);
            Assert.Equal(pushed.Id, Assert.Single(_older.Entries).Id);
        }

        private async Task FailAPushAsync()
        {
            _store.BeforeAppend = () => throw new TimeoutException("The append failed.");
            await _studio.PushAsync();
            _store.BeforeAppend = null;
            Assert.Equal(SyncPhase.NotInSync, _studio.Phase);
        }

        private async Task FailThePushOfAPullAsync()
        {
            _store.BeforeAppend = () => throw new TimeoutException("The append failed.");
            await _studio.JoinAsync();
            _store.BeforeAppend = null;
            await SettleAsync();

            Assert.False(_studio.IsJoined);
            Assert.Equal(SyncPhase.NotInSync, _studio.Phase);
            Assert.Equal("The append failed.", _studio.ErrorMessage);
            Assert.Equal(0, _studio.PendingMessages);
        }

        // The held write goes to the store with the older data.
        private async Task RestartOnOlderDataAsync(StoreGate gate)
        {
            _store.SetFail(true);
            await ReplaceWithOlderDataAsync();
            gate.Release();
            _store.SetFail(false);
        }

        private async Task AssertTheOldSaveIsKeptAsync()
        {
            var snapshot = await _older.ReadSnapshotAsync();
            Assert.Equal(ProjectStateHash.Compute(_olderModel), ProjectStateHash.Compute(ModelOf(snapshot)));
            Assert.Single(_older.Entries);
        }

        private async Task StartWithCompositionsAsync()
        {
            _studio.Start(Options("Studio"));
            await WaitUntilAsync(() => _studio.IsJoined, detail: () => $"status={_studio.Status}");

            for (var i = 0; i < CompositionCount; i++)
                _project.CompositionManager.AddItem(typeof(Composition));
            await WaitUntilAsync(() => _studio.PendingMessages == 0 && _studio.LastAppliedId >= _studio.LastSentId && _studio.IsInSync,
                detail: () => $"status={_studio.Status} pending={_studio.PendingMessages}");
        }

        // Another store comes behind the address. Its tail is below the position.
        private async Task ReplaceWithOlderDataAsync()
        {
            await WriteEntryAndSnapshotAsync(_older, _olderModel);
            _store.Replace(_older);
        }

        private Task WaitForNotInSyncAsync()
            => WaitUntilAsync(() => _studio.Phase == SyncPhase.NotInSync, detail: () => $"status={_studio.Status} error={_studio.ErrorMessage}");

        // Each store check begins with a write of the peer.
        private Task WaitForStoreChecksAsync(int count)
        {
            var start = _store.PeerWrites;
            return WaitUntilAsync(() => _store.PeerWrites >= start + count, detail: () => $"writes={_store.PeerWrites}");
        }

        private void AssertProjectIsKept(string hash)
        {
            Assert.False(_studio.IsJoined);
            AssertProject(hash);
        }

        private void AssertProject(string hash)
        {
            Assert.Equal(hash, ProjectStateHash.Compute(_project));
            Assert.Equal(CompositionCount, _project.CompositionManager.ManagerData.Items.Count);
            Assert.Equal(CompositionCount, _undo.StepCount);
        }
    }
}
