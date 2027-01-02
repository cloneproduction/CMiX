using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Visibility;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Persistence;

// The six repository lists are not part of a project. ProjectSession empties them on a peer snapshot,
// on File > New and on File > Open, and the repository lets the items go.
public class ProjectSessionTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Create_ANewSession_LeavesTheUndoStackEmpty()
    {
        var (provider, _, _) = windows.ShowMainWindow();

        var undoManager = provider.GetRequiredService<UndoManager>();

        Assert.Equal(0, undoManager.StepCount);
        Assert.False(undoManager.CanUndo);
    }

    [AvaloniaFact]
    public void ClearAll_AFullProject_EmptiesTheListsAndTheRepository()
    {
        var (provider, _, viewModel) = windows.ShowMainWindow();

        viewModel.TextureManager.Edits.AddItem(typeof(CheckerBoard));
        TestServiceProviderFactory.Pump();

        Assert.Single(viewModel.TextureManager.ManagerData.Items);

        provider.GetRequiredService<ProjectSession>().ClearAll();
        TestServiceProviderFactory.Pump();

        Assert.Empty(viewModel.TextureManager.ManagerData.Items);
        Assert.Empty(viewModel.ControlRepository.Textures);
    }

    [AvaloniaFact]
    public void ClearAll_OfASession_LeavesNoUndoStep()
    {
        var (provider, _, viewModel) = windows.ShowMainWindow();
        viewModel.Project.Name.Value = "Show";
        viewModel.Project.Hidden.Value = true;

        provider.GetRequiredService<ProjectSession>().ClearAll();

        Assert.Null(viewModel.Project.Name.Value);
        Assert.False(viewModel.Project.Hidden.Value);
        Assert.Equal(0, provider.GetRequiredService<UndoManager>().StepCount);
    }

    [AvaloniaFact]
    public void ClearAll_OfFourCompositions_SendsOneMessage()
    {
        var (provider, _, viewModel) = windows.ShowMainWindow();
        AddFourCompositions(viewModel);
        viewModel.TextureManager.Edits.AddItem(typeof(CheckerBoard));
        TestServiceProviderFactory.Pump();
        var recorder = Record(provider);

        provider.GetRequiredService<ProjectSession>().ClearAll();
        TestServiceProviderFactory.Pump();

        var message = Assert.IsType<MessageTransaction>(Assert.Single(recorder.Outgoing));
        var list = viewModel.Project.CompositionManager.ManagerData.ID;
        Assert.Equal(4, message.Messages.OfType<MessageRemoveItem>().Count(remove => remove.ID == list));
    }

    [AvaloniaFact]
    public void LoadProject_OverFourCompositions_SendsNoRemove()
    {
        var (provider, _, viewModel) = windows.ShowMainWindow();
        var session = provider.GetRequiredService<ProjectSession>();
        AddFourCompositions(viewModel);
        var model = session.CaptureProject();
        TestServiceProviderFactory.Pump();
        var recorder = Record(provider);

        session.LoadProject(model);
        TestServiceProviderFactory.Pump();

        Assert.Empty(recorder.Outgoing);
        Assert.Equal(4, viewModel.Project.CompositionManager.ManagerData.Items.Count);
    }

    [AvaloniaFact]
    public void ClearAll_OfFourCompositions_RefreshesTheVisibilityOneTime()
    {
        var (provider, _, viewModel) = windows.ShowMainWindow();
        var session = provider.GetRequiredService<ProjectSession>();
        var visibility = provider.GetRequiredService<VisibilityProcessor>();
        var raised = 0;
        visibility.Changed += () => raised++;

        for (var call = 0; call < 2; call++)
        {
            AddFourCompositions(viewModel);
            viewModel.TextureManager.Edits.AddItem(typeof(CheckerBoard));
            raised = 0;

            session.ClearAll();

            Assert.Equal(1, raised);
            Assert.Equal([viewModel.Project.ID], visibility.VisibleIds);
        }
    }

    [AvaloniaFact]
    public void LoadProject_OverFourCompositions_RefreshesTheVisibilityOneTime()
    {
        var (provider, _, viewModel) = windows.ShowMainWindow();
        var session = provider.GetRequiredService<ProjectSession>();
        var visibility = provider.GetRequiredService<VisibilityProcessor>();
        AddFourCompositions(viewModel);
        CompositionsOf(viewModel)[0].Solo.Value = true;
        CompositionsOf(viewModel)[1].Hidden.Value = true;
        var model = session.CaptureProject();
        var raised = 0;
        visibility.Changed += () => raised++;

        for (var call = 0; call < 2; call++)
        {
            raised = 0;

            session.LoadProject(model);

            Assert.Equal(1, raised);
            Assert.Equal([false, true, true, true], CompositionsOf(viewModel).Select(composition => visibility.IsHidden(composition.ID)));
            Assert.Equal([false, true, true, true], viewModel.ProjectTree.Roots.Select(root => root.Visibility.IsMutedBySolo));
        }
    }

    [AvaloniaFact]
    public void LoadProject_AFailedApply_LeavesNoHold()
    {
        var (provider, _, viewModel) = windows.ShowMainWindow();
        var session = provider.GetRequiredService<ProjectSession>();
        var visibility = provider.GetRequiredService<VisibilityProcessor>();
        AddFourCompositions(viewModel);
        var model = session.CaptureProject();
        model.PreviewItem = null;
        var raised = 0;
        visibility.Changed += () => raised++;

        for (var call = 0; call < 2; call++)
        {
            raised = 0;

            Assert.ThrowsAny<Exception>(() => session.LoadProject(model));

            Assert.Equal(1, raised);
            Assert.Equal([viewModel.Project.ID], visibility.VisibleIds);

            AddFourCompositions(viewModel);

            Assert.All(CompositionsOf(viewModel), composition => Assert.Contains(composition.ID, visibility.VisibleIds));
        }
    }

    // One refresh is for the project and one is for the lists of the tabs.
    [AvaloniaFact]
    public async Task SnapshotApplied_OverThreeTextures_RefreshesTheVisibilityOneTimeForTheLists()
    {
        var store = new InMemorySyncStore();
        var (provider, _, viewModel) = windows.ShowMainWindow(services => services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => _ => store));
        using var peer = provider.GetRequiredService<SyncPeer>();
        peer.StartAsStudio(provider.GetRequiredService<ControlMessenger>(), action => Dispatcher.UIThread.Post(action), SyncOptions.Defaults);
        await WaitUntil(() => peer.IsJoined);
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        var model = provider.GetRequiredService<ProjectSession>().CaptureProject();
        var visibility = provider.GetRequiredService<VisibilityProcessor>();
        var raised = 0;
        visibility.Changed += () => raised++;
        var raisedAtSnapshots = new List<int>();
        // The session handles the snapshot before this handler.
        peer.SnapshotApplied += (_, _) => raisedAtSnapshots.Add(raised);

        for (var call = 1; call <= 2; call++)
        {
            for (var i = 0; i < 3; i++)
                viewModel.TextureManager.Edits.AddItem(typeof(CheckerBoard));
            raised = 0;

            await store.AppendAsync(SnapshotOfAnotherPeer(model));
            await WaitUntil(() => raisedAtSnapshots.Count == call);

            Assert.Equal(2, raisedAtSnapshots[^1]);
            Assert.Empty(viewModel.TextureManager.ManagerData.Items);
            Assert.Equal([viewModel.Project.ID, CompositionsOf(viewModel)[0].ID], visibility.VisibleIds);
        }
    }

    private static byte[] SnapshotOfAnotherPeer(ProjectModel model) =>
        MessagePackSerialization.Serialize(new MessageEnvelope
        {
            SenderID = Guid.NewGuid().ToString(),
            MessageID = Guid.NewGuid(),
            Protocol = SyncProtocol.Version,
            Payload = new MessageProjectSnapshot(Guid.NewGuid(), model)
        });

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 1000 && !condition(); i++)
            await Task.Delay(10);
        Assert.True(condition());
    }

    private static IReadOnlyList<Composition> CompositionsOf(Main viewModel) =>
        viewModel.Project.CompositionManager.ManagerData.Items.Cast<Composition>().ToList();

    private static void AddFourCompositions(Main viewModel)
    {
        for (var i = 0; i < 4; i++)
            viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
    }

    private static RecordingMessageSender Record(IServiceProvider provider)
    {
        var messenger = provider.GetRequiredService<ControlMessenger>();
        messenger.IsPeerGateClosed = false;
        var recorder = new RecordingMessageSender();
        messenger.Register(recorder);
        return recorder;
    }
}
