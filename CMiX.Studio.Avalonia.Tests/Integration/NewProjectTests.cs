using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Notices;
using CMiX.Studio.Avalonia.Prompts;
using CMiX.Studio.Avalonia.Session;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Lists;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests.Integration
{
    // Covers what File > New has to empty. ProjectSession.ClearAll sweeps the six top level repository
    // managers and the composition manager, which only reaches a control that one of those still
    // references; everything else has to be released by the teardown of its owner. A control that
    // owns managers of its own, a material with its two texture slots for instance, therefore kept
    // its contents registered in the repository after a new project, and since the textures tab
    // lists the whole repository rather than one manager's items, those textures stayed on screen.
    public class NewProjectTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static TabRepository SelectTab(Views.Windows.MainWindow window, string toolTipText)
        {
            var tabControl = TestServiceProviderFactory.MainTabControl(window);
            var tab = tabControl.Items.OfType<TabRepository>().Single(t => t.ToolTipText == toolTipText);
            tabControl.SelectedItem = tab;
            TestServiceProviderFactory.Pump();
            return tab;
        }

        // The type picker buttons live in a popup, which is hosted next to the window content rather
        // than inside the panel that opened it, so they are matched by the manager they bound to
        // instead of by their position in the tree. That match is also the assertion that the button
        // reaches the intended manager and not some other instance of the transient PrefabManager.
        private static void CreateThroughPopup(Views.Windows.MainWindow window, PrefabManager manager, string caption, Type prefabType)
        {
            var toggle = window.GetVisualDescendants().OfType<ToggleButton>()
                .Single(t => (t.Content as string) == caption && ReferenceEquals(t.DataContext, manager));
            toggle.IsChecked = true;
            TestServiceProviderFactory.Pump();

            var button = window.GetVisualDescendants().OfType<Button>()
                .Single(b => (b.CommandParameter as Type) == prefabType && ReferenceEquals(b.DataContext, manager));
            button.Command!.Execute(button.CommandParameter);
            TestServiceProviderFactory.Pump();
        }

        [AvaloniaFact]
        public void NewProject_ATextureOfTheTexturesTab_ClearsIt()
        {
            var (provider, window, viewModel) = windows.ShowMainWindow();
            SelectTab(window, "Textures");

            CreateThroughPopup(window, viewModel.TextureManager, "New Texture", typeof(CheckerBoard));

            var texture = Assert.Single(viewModel.TextureManager.ManagerData.Items);
            Assert.Contains(viewModel.ControlRepository.Textures, item => ReferenceEquals(item, texture));
            provider.GetRequiredService<FakeUnsavedChangesPrompt>().Answer = UnsavedChangesChoice.DontSave;

            viewModel.ProjectFile.NewProjectCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            Assert.Empty(viewModel.TextureManager.ManagerData.Items);
            Assert.Empty(viewModel.ControlRepository.Textures);
        }

        // The textures of a loaded project are reachable only through the composition graph, so this
        // is the case the reported symptom came from: the slot textures sit in the entity's material
        // rather than in any of the swept managers, and they have to come down with the composition.
        [AvaloniaFact]
        public void NewProject_ALoadedProject_ClearsItsTextures()
        {
            using var temp = TempFolder.Create("newproject");
            var path = temp.PathOf("project.cmix");
            ProjectFixtures.WriteProjectWithMaterialTextures(path);

            var (provider, _, viewModel) = windows.ShowMainWindow();

            // A composition of the file, loaded the way ProjectSession.LoadProject loads it.
            var projectModel = ProjectSerializer.Load(path);
            var compositionModel = (CompositionModel)projectModel.CompositionManager.ManagerData.Items.First();
            viewModel.Project.CompositionManager.AddItemFromModel(compositionModel);
            TestServiceProviderFactory.Pump();

            Assert.Equal(2, viewModel.ControlRepository.Textures.Count);
            provider.GetRequiredService<FakeUnsavedChangesPrompt>().Answer = UnsavedChangesChoice.DontSave;

            viewModel.ProjectFile.NewProjectCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            Assert.Empty(viewModel.ControlRepository.Compositions);
            Assert.Empty(viewModel.ControlRepository.Textures);
            // Only the project is left, and it is the same object as before.
            Assert.Same(viewModel.Project, Assert.Single(viewModel.ControlRepository.Controls));
        }
    }
}
