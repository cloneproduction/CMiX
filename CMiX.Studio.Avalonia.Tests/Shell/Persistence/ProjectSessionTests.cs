using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Engine;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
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

        viewModel.TextureManager.AddItem(typeof(CheckerBoard));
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
        viewModel.TextureManager.AddItem(typeof(CheckerBoard));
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
            viewModel.TextureManager.AddItem(typeof(CheckerBoard));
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
            Assert.Equal([false, true, true, true], viewModel.ProjectTree.Roots.Select(root => root.IsMutedBySolo));
            Assert.True(viewModel.ProjectTree.IsAnySolo);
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

    private static IReadOnlyList<Composition> CompositionsOf(Main viewModel) =>
        viewModel.Project.CompositionManager.ManagerData.Items.Cast<Composition>().ToList();

    private static void AddFourCompositions(Main viewModel)
    {
        for (var i = 0; i < 4; i++)
            viewModel.Project.CompositionManager.AddItem(typeof(Composition));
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
