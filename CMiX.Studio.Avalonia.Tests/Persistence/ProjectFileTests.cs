// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Compositing;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Notices;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Windows;
using Microsoft.Extensions.DependencyInjection;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Persistence
{
    // A file that opens while the Studio and the engine share one store.
    public class ProjectFileTests : IDisposable
    {
        private readonly TestWindows windows = new();
        private readonly InMemorySyncStore store = new();
        private readonly List<SyncPeer> peers = new();

        public void Dispose()
        {
            foreach (var peer in peers)
                peer.Dispose();
            windows.Dispose();
        }

        [AvaloniaFact]
        public async Task OpenProjectFromPath_WhenTheLoadFails_PushesTheEmptyProjectBeforeTheDialog()
        {
            using var temp = TempFolder.Create("projectfile");
            var path = WriteProject(temp);
            var notice = new StoreNotice(store);
            var (provider, viewModel) = ShowStudio(services =>
            {
                services.AddSingleton<ISyncTarget, FailingLoadTarget>();
                services.AddSingleton<IMessageNotice>(notice);
            });
            AddFourCompositions(viewModel);
            await StartAndJoinStudio(provider);
            Assert.Equal(4, await CompositionsIn(store));

            await viewModel.ProjectFile.OpenProjectFromPath(path);

            Assert.Equal(0, notice.CompositionsInTheStore);
            Assert.Null(viewModel.ProjectFile.ProjectPath);
            Assert.False(viewModel.ProjectFile.HasUnsavedChanges);
        }

        [AvaloniaFact]
        public async Task OpenProjectFromPath_WhenTheLoadFailsInAnOutage_EmptiesTheEngineAfterTheReconnect()
        {
            using var temp = TempFolder.Create("projectfile");
            var path = WriteProject(temp);
            var (provider, viewModel) = ShowStudio(services => services.AddSingleton<ISyncTarget, FailingLoadTarget>());
            AddFourCompositions(viewModel);
            await StartAndJoinStudio(provider);
            var engine = StartEngine();
            await WaitUntil(() => CompositionsOf(engine) == 4);

            store.SimulateDisconnect("The server is down.");
            await viewModel.ProjectFile.OpenProjectFromPath(path);
            store.SimulateReconnect();

            await WaitUntil(() => CompositionsOf(engine) == 0);
            Assert.Equal(0, CompositionsOf(viewModel.Project));
        }

        [AvaloniaFact]
        public async Task OpenProjectFromPath_WhileThePeerIsNotJoined_SendsNothing()
        {
            using var temp = TempFolder.Create("projectfile");
            var path = WriteProject(temp);
            var (provider, viewModel) = ShowStudio(_ => { });
            AddFourCompositions(viewModel);
            // An entry that the Studio does not have keeps its peer out of sync.
            await store.ConnectAsync(CancellationToken.None);
            await store.AppendAsync(new byte[] { 0 });
            var peer = StartStudio(provider);
            await WaitUntil(() => peer.Phase == SyncPhase.NotInSync);

            await viewModel.ProjectFile.OpenProjectFromPath(path);
            TestServiceProviderFactory.Pump();

            Assert.Equal(path, viewModel.ProjectFile.ProjectPath);
            Assert.Equal(1, CompositionsOf(viewModel.Project));
            Assert.False(peer.IsJoined);
            Assert.Equal(0, peer.PendingMessages);
            Assert.Single(store.Entries);
        }

        private static string WriteProject(TempFolder temp)
        {
            var path = temp.PathOf("project.cmix");
            ProjectFixtures.WriteProjectWithTextures(path);
            return path;
        }

        private (IServiceProvider Provider, Main ViewModel) ShowStudio(Action<IServiceCollection> replace)
        {
            var (provider, _, viewModel) = windows.ShowMainWindow(services =>
            {
                services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => store);
                replace(services);
            });
            return (provider, viewModel);
        }

        private static void AddFourCompositions(Main viewModel)
        {
            for (var i = 0; i < 4; i++)
                viewModel.Project.CompositionManager.AddItem(typeof(Composition));
        }

        private async Task StartAndJoinStudio(IServiceProvider provider)
        {
            var peer = StartStudio(provider);
            await WaitUntil(() => peer.IsJoined);
        }

        private SyncPeer StartStudio(IServiceProvider provider)
        {
            var peer = provider.GetRequiredService<SyncPeer>();
            peers.Add(peer);
            peer.StartAsStudio(provider.GetRequiredService<ControlMessenger>(), action => Dispatcher.UIThread.Post(action), SyncOptions.Defaults);
            return peer;
        }

        private Project StartEngine()
        {
            var provider = TestServiceProviderFactory.Create(services => services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => store));
            var project = provider.GetRequiredService<Project>();
            var peer = provider.GetRequiredService<SyncPeer>();
            peers.Add(peer);
            peer.SetDispatcher(action => Dispatcher.UIThread.Post(action));
            peer.StartAsEngineInline(SyncOptions.Defaults);
            return project;
        }

        private static int CompositionsOf(Project project) => project.CompositionManager.ManagerData.Items.Count;

        private static async Task WaitUntil(Func<bool> condition)
        {
            for (var i = 0; i < 1000 && !condition(); i++)
                await Task.Delay(10);
            Assert.True(condition());
        }

        private static async Task<int> CompositionsIn(InMemorySyncStore store)
        {
            var snapshot = await store.ReadSnapshotAsync();
            var model = MessagePackSerialization.Deserialize<ProjectModel>(new ReadOnlyMemory<byte>(snapshot.Model));
            return model.CompositionManager.ManagerData.Items.Count();
        }

        // A sync target that fails in the middle of a load.
        private sealed class FailingLoadTarget : ISyncTarget
        {
            private readonly Project _project;

            public FailingLoadTarget(Project project) => _project = project;

            public ProjectModel Capture() => (ProjectModel)_project.ToModel();

            public void ApplySnapshot(ProjectModel model)
            {
                _project.ApplySnapshot(model);
                throw new InvalidOperationException("The apply failed.");
            }

            public void Apply(IMessage message)
            {
            }
        }

        // Keeps what the store holds at the moment the dialog opens.
        private sealed class StoreNotice : IMessageNotice
        {
            private readonly InMemorySyncStore _store;

            public StoreNotice(InMemorySyncStore store) => _store = store;

            public int? CompositionsInTheStore { get; private set; }

            public async Task ShowErrorAsync(string text, string title) => CompositionsInTheStore = await CompositionsIn(_store);
        }
    }
}
