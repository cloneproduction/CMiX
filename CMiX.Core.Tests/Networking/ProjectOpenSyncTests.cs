using CMiX.Core.Compositing;
using CMiX.Core.Modulation;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;
using CMiX.Core.Persistence;
using CMiX.Core.Tempo;
using CMiX.Core.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking
{
    // A peer that opens a project file must leave every other peer with the same project.
    public class ProjectOpenSyncTests
    {
        private sealed class ProjectPeer : IDisposable
        {
            public Project Project { get; }
            public UndoManager UndoManager { get; }
            public SyncPeer Peer { get; }
            public ISyncTarget Target { get; }

            public ProjectPeer(ISyncStore store, bool isWriter)
            {
                var provider = TestServiceProviderFactory.Create();
                Project = provider.GetRequiredService<Project>();
                UndoManager = provider.GetRequiredService<UndoManager>();
                var messenger = provider.GetRequiredService<ControlMessenger>();
                Target = provider.GetRequiredService<ISyncTarget>();
                Peer = CreatePeer(Target, store, messenger, isWriter);
                messenger.Register(Peer);
            }

            public void Dispose() => Peer.Dispose();
        }

        // A project with one of each kind of part that a file holds.
        private static ProjectModel SavedProject()
        {
            var source = TestServiceProviderFactory.Create().GetRequiredService<Project>();

            var addresses = source.RedisAddressRegistry.AddressManager;
            addresses.AddItem(typeof(RedisAddress));
            ((RedisAddress)addresses.SelectedItem).Value = "PouetPouet";

            source.CompositionManager.AddItem(typeof(Composition));
            source.CompositionManager.AddItem(typeof(Composition));
            source.MasterBeat.Period.Value = 437.5f;
            source.Name.Value = "Saved project";
            source.OutputMappingManager.Items[0].Name.Value = "Left wall";

            return (ProjectModel)source.ToModel();
        }

        // Opens a file the way the studio does: the file is applied as one project, then pushed.
        private static async Task Open(ProjectPeer studio, ProjectModel model)
        {
            studio.Target.ApplySnapshot(model);
            await studio.Peer.PushWhenJoinedAsync();
        }

        [Fact]
        public async Task Open_OnTheStudio_GivesTheEngineTheSameProject()
        {
            var store = new InMemorySyncStore();
            using var studio = new ProjectPeer(store, isWriter: true);
            studio.Peer.StartAndJoin(Options("studio"));
            await WaitUntilAsync(() => studio.Peer.IsJoined);
            using var engine = new ProjectPeer(store, isWriter: false);
            engine.Peer.StartAndJoin(Options("engine"));
            await WaitUntilAsync(() => engine.Peer.IsJoined);

            await Open(studio, SavedProject());

            await AssertTheEngineHasTheProjectAsync(studio, engine);
        }

        [Fact]
        public async Task OpenProject_DuringAPushFromNotInSync_ReachesTheEngine()
        {
            var inner = new InMemorySyncStore();
            var store = new WrappingSyncStore(inner);
            using var studio = new ProjectPeer(store, isWriter: true);
            await StartNotInSyncAsync(studio, inner);
            using var engine = new ProjectPeer(inner, isWriter: false);
            engine.Peer.StartAndJoin(Options("engine"));
            await WaitUntilAsync(() => engine.Peer.IsJoined);
            var gate = new StoreGate();
            store.BeforeAppend = gate.Hold;
            var push = studio.Peer.PushAsync();
            await WaitUntilAsync(() => gate.IsReached);
            store.BeforeAppend = null;

            var open = Open(studio, SavedProject());
            gate.Release();
            await push;
            await open;

            await AssertTheEngineHasTheProjectAsync(studio, engine);
        }

        [Fact]
        public async Task OpenProject_WhileNotInSync_PushesNothing()
        {
            var store = new InMemorySyncStore();
            using var studio = new ProjectPeer(store, isWriter: true);
            await StartNotInSyncAsync(studio, store);
            var snapshot = await store.ReadSnapshotAsync();

            await Open(studio, SavedProject());
            await SettleAsync();

            Assert.Equal(SyncPhase.NotInSync, studio.Peer.Phase);
            Assert.Single(store.Entries);
            Assert.Equal(snapshot.StreamId, await store.ReadSnapshotIdAsync());
        }

        private static async Task StartNotInSyncAsync(ProjectPeer studio, InMemorySyncStore store)
        {
            await WriteEntryAndSnapshotAsync(store, ModelWithOneComposition());
            studio.Peer.Start(Options("studio"));
            await WaitUntilAsync(() => studio.Peer.Phase == SyncPhase.NotInSync, detail: () => $"status={studio.Peer.Status}");
        }

        private static async Task AssertTheEngineHasTheProjectAsync(ProjectPeer studio, ProjectPeer engine)
        {
            var expected = ProjectStateHash.Compute(studio.Project);
            await WaitUntilAsync(
                () => ProjectStateHash.Compute(engine.Project) == expected,
                detail: () => $"studio addresses=[{Addresses(studio.Project)}] engine addresses=[{Addresses(engine.Project)}] "
                              + $"studio compositions={studio.Project.CompositionManager.ManagerData.Items.Count} "
                              + $"engine compositions={engine.Project.CompositionManager.ManagerData.Items.Count}");
        }

        private static string Addresses(Project project) =>
            string.Join(",", project.RedisAddressRegistry.Addresses.Select(a => a.Value));
    }
}
