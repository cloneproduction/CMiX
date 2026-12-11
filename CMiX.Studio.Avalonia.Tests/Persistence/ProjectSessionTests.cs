using Avalonia.Headless.XUnit;
using CMiX.Core.Texturing.Sources;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.Persistence;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Persistence
{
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
    }
}
