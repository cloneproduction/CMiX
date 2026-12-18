// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using CMiX.Core;
using CMiX.Core.Assets;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Networking;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;
using CMiX.Core.Rendering;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Sources;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.Notices;
using CMiX.Studio.Avalonia.Prompts;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Integration
{
    // File > Open replaces the session with the file that it loads. A second open of the same file adds no copy.
    public class OpenProjectTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        // The counts the reported symptom is visible in, plus the layers and the total, which
        // catch anything the per type collections would miss. The project is not counted:
        // it stays in the repository for the whole session.
        private static (int Compositions, int Layers, int Entities, int Textures, int Controls)
            Counts(ControlRepository repository) =>
            (repository.Compositions.Count, repository.Layers.Count, repository.Entities.Count,
             repository.Textures.Count, repository.Controls.Count(control => control is not Project));

        [AvaloniaFact]
        public async Task OpenProject_OpenedTwice_ReplacesTheFirstLoadInsteadOfAccumulating()
        {
            using var temp = TempFolder.Create("openproject");
            var path = temp.PathOf("project.cmix");
            ProjectFixtures.WriteProjectWithTextures(path);

            var (_, _, viewModel) = windows.ShowMainWindow();
            var repository = viewModel.ControlRepository;

            await viewModel.ProjectFile.OpenProjectFromPath(path);
            TestServiceProviderFactory.Pump();

            var afterFirstLoad = Counts(repository);
            Assert.Equal((1, 1, 1, 2, 5), afterFirstLoad);
            // Held by reference rather than by count, so the second load has to be shown to
            // have released these very instances and not merely to hold the same number.
            var firstLoadControls = repository.Controls.Where(control => control is not Project).ToList();

            await viewModel.ProjectFile.OpenProjectFromPath(path);
            TestServiceProviderFactory.Pump();

            Assert.Equal(afterFirstLoad, Counts(repository));
            foreach (var control in firstLoadControls)
                Assert.DoesNotContain(repository.Controls, item => ReferenceEquals(item, control));

            Assert.Equal(path, viewModel.ProjectFile.ProjectPath);
        }

        // The session is only swept once the file has been parsed and has yielded a composition, so
        // a file that cannot be read leaves what is open untouched instead of emptying the session
        // and then reporting the failure over an empty window.
        [AvaloniaFact]
        public async Task OpenProject_OnAFileThatFailsToParse_LeavesTheOpenSessionIntact()
        {
            using var temp = TempFolder.Create("openproject");
            var path = temp.PathOf("project.cmix");
            var corruptPath = temp.PathOf("corrupt.cmix");
            ProjectFixtures.WriteProjectWithTextures(path);
            File.WriteAllText(corruptPath, "{ this is not a project");

            var (provider, _, viewModel) = windows.ShowMainWindow();
            var repository = viewModel.ControlRepository;

            await viewModel.ProjectFile.OpenProjectFromPath(path);
            TestServiceProviderFactory.Pump();

            var afterFirstLoad = Counts(repository);
            var loadedControls = repository.Controls.ToList();

            // The failure goes to the notice log.
            await viewModel.ProjectFile.OpenProjectFromPath(corruptPath);
            TestServiceProviderFactory.Pump();

            Assert.Equal(NoticeLevel.Error, provider.GetRequiredService<NoticeLog>().Latest?.Level);

            Assert.Equal(afterFirstLoad, Counts(repository));
            foreach (var control in loadedControls)
                Assert.Contains(repository.Controls, item => ReferenceEquals(item, control));

            Assert.Equal(path, viewModel.ProjectFile.ProjectPath);
        }

        // The undo stack of the replaced session refers to instances the open released, so it goes
        // down with the session; left standing, an undo of a delete recorded before the open would
        // reinsert a control of the old session into the new one. What is measured is that an open
        // leaves the same number of steps behind whether or not the session it replaced had a
        // history of its own, which since the load stopped recording is none either way.
        [AvaloniaFact]
        public async Task OpenProject_AfterEdits_DropsTheUndoHistoryOfTheSessionItReplaces()
        {
            using var temp = TempFolder.Create("openproject");
            var path = temp.PathOf("project.cmix");
            ProjectFixtures.WriteProjectWithTextures(path);

            var fromAnUntouchedSession = await CountUndoStepsLeftByAnOpen(path, withEditsBeforeTheOpen: false);
            var fromAnEditedSession = await CountUndoStepsLeftByAnOpen(path, withEditsBeforeTheOpen: true);

            Assert.Equal(fromAnUntouchedSession, fromAnEditedSession);
        }

        // Opens the file in a fresh session, optionally after an add and a delete that leave two
        // entries on the stack, and reports how many undo steps the open left behind.
        private async Task<int> CountUndoStepsLeftByAnOpen(string path, bool withEditsBeforeTheOpen)
        {
            var (provider, _, viewModel) = windows.ShowMainWindow();
            var undoManager = provider.GetRequiredService<UndoManager>();
            var compositionManager = viewModel.Project.CompositionManager;
            Composition? discarded = null;

            if (withEditsBeforeTheOpen)
            {
                compositionManager.AddItem(typeof(Composition));
                discarded = (Composition)compositionManager.SelectedItem;
                compositionManager.RemoveItem(discarded);
                TestServiceProviderFactory.Pump();
                Assert.True(undoManager.CanUndo);
            }

            await viewModel.ProjectFile.OpenProjectFromPath(path);
            TestServiceProviderFactory.Pump();

            if (discarded is not null)
                Assert.DoesNotContain(viewModel.ControlRepository.Compositions,
                    item => ReferenceEquals(item, discarded));

            // Bounded by more than the stack's own cap, so a command that fails to pop cannot spin.
            var steps = 0;
            for (; steps < 256 && undoManager.CanUndo; steps++)
                viewModel.UndoCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            Assert.False(undoManager.CanUndo);
            return steps;
        }

        // An open leaves no step on the undo stack, so Ctrl+Z after an open does nothing.
        [AvaloniaFact]
        public async Task OpenProject_AFile_LeavesNothingOnTheUndoStack()
        {
            using var temp = TempFolder.Create("openproject");
            var path = temp.PathOf("project.cmix");
            ProjectFixtures.WriteProjectWithTextures(path);

            var (provider, _, viewModel) = windows.ShowMainWindow();
            var undoManager = provider.GetRequiredService<UndoManager>();

            await viewModel.ProjectFile.OpenProjectFromPath(path);
            TestServiceProviderFactory.Pump();

            Assert.False(undoManager.CanUndo);
            Assert.False(undoManager.CanRedo);
        }

        // Recording is only off for the duration of the load, so the first thing the user does after
        // an open records the one step it should and undoes it without touching what was loaded.
        [AvaloniaFact]
        public async Task OpenProject_ThenAUserAction_RecordsOneStepAndUndoesItCleanly()
        {
            using var temp = TempFolder.Create("openproject");
            var path = temp.PathOf("project.cmix");
            ProjectFixtures.WriteProjectWithTextures(path);

            var (provider, _, viewModel) = windows.ShowMainWindow();
            var undoManager = provider.GetRequiredService<UndoManager>();
            var repository = viewModel.ControlRepository;

            await viewModel.ProjectFile.OpenProjectFromPath(path);
            TestServiceProviderFactory.Pump();

            var loaded = repository.Controls.ToList();

            viewModel.Project.CompositionManager.AddItem(typeof(Composition));
            var added = (Composition)viewModel.Project.CompositionManager.SelectedItem;
            TestServiceProviderFactory.Pump();

            Assert.True(undoManager.CanUndo);

            var steps = 0;
            for (; steps < 256 && undoManager.CanUndo; steps++)
                viewModel.UndoCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            Assert.Equal(1, steps);
            Assert.DoesNotContain(repository.Compositions, item => ReferenceEquals(item, added));
            foreach (var control in loaded)
                Assert.Contains(repository.Controls, item => ReferenceEquals(item, control));
        }

        // File > New still has to empty a session that came from an open rather than from the
        // managers, which is the case the reset the open path now shares with it has to keep working.
        [AvaloniaFact]
        public async Task NewProject_AfterAnOpen_StillClearsEverything()
        {
            using var temp = TempFolder.Create("openproject");
            var path = temp.PathOf("project.cmix");
            ProjectFixtures.WriteProjectWithTextures(path);

            var (_, _, viewModel) = windows.ShowMainWindow();

            await viewModel.ProjectFile.OpenProjectFromPath(path);
            TestServiceProviderFactory.Pump();
            await viewModel.ProjectFile.OpenProjectFromPath(path);
            TestServiceProviderFactory.Pump();

            viewModel.ProjectFile.NewProjectCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            Assert.Equal((0, 0, 0, 0, 0), Counts(viewModel.ControlRepository));
            Assert.Null(viewModel.ProjectFile.ProjectPath);
        }

        // File > New gives the output mappings and the project name the values
        // of a new project. The master beat keeps its tempo, and the undo stack stays empty.
        [AvaloniaFact]
        public async Task NewProject_AfterAnOpen_ResetsTheOutputMappingsAndTheName()
        {
            using var temp = TempFolder.Create("openproject");
            var path = temp.PathOf("project.cmix");
            ProjectFixtures.WriteProjectWithRenamedOutputMappings(path);

            var (provider, _, viewModel) = windows.ShowMainWindow();
            var undoManager = provider.GetRequiredService<UndoManager>();
            var project = viewModel.Project;
            var slots = project.OutputMappingManager.Items;

            await viewModel.ProjectFile.OpenProjectFromPath(path);
            TestServiceProviderFactory.Pump();
            project.Name.Value = "Saved Project";
            project.MasterBeat.Period.Value = 437.5f;
            TestServiceProviderFactory.Pump();

            Assert.Equal("LeftWall", slots[3].Name.Value);
            Assert.Equal("Saved Project", project.Name.Value);
            var period = project.MasterBeat.Period.Value;
            provider.GetRequiredService<FakeUnsavedChangesPrompt>().Answer = UnsavedChangesChoice.DontSave;

            viewModel.ProjectFile.NewProjectCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            Assert.Equal("Output 4", slots[3].Name.Value);
            Assert.Equal(1920, slots[3].Resolution.X.Value);
            Assert.Equal(1080, slots[3].Resolution.Y.Value);
            Assert.Null(project.Name.Value);
            Assert.Equal(period, project.MasterBeat.Period.Value);
            Assert.False(undoManager.CanUndo);
            Assert.False(undoManager.CanRedo);
        }

        // An open loads every composition of the file in file order. Each one keeps its own layer
        // and the id it has in the file. The composition that was selected at save time is selected
        // again.
        [AvaloniaFact]
        public async Task OpenProject_WithThreeCompositions_OpensEachOneAndRestoresTheSavedSelection()
        {
            using var temp = TempFolder.Create("openproject");
            var path = temp.PathOf("project.cmix");
            ProjectFixtures.WriteProjectWithThreeCompositions(path);

            var saved = ProjectSerializer.Load(path).CompositionManager.ManagerData;
            Assert.Equal(1, saved.SelectedIndex);
            var savedIDs = saved.Items.Select(item => ((IItemModel)item).ID).ToList();
            Assert.Equal(3, savedIDs.Count);

            var (_, _, viewModel) = windows.ShowMainWindow();
            var compositionManager = viewModel.Project.CompositionManager;

            await viewModel.ProjectFile.OpenProjectFromPath(path);
            TestServiceProviderFactory.Pump();

            var compositions = compositionManager.ManagerData.Items.Cast<Composition>().ToList();
            Assert.Equal(3, compositions.Count);

            var suffixes = new[] { "A", "B", "C" };
            for (var i = 0; i < suffixes.Length; i++)
            {
                Assert.Equal("Composition" + suffixes[i], compositions[i].Name.Value);
                var layer = (Layer)Assert.Single(compositions[i].LayerManager.ManagerData.Items);
                Assert.Equal("Layer" + suffixes[i], layer.Name.Value);
            }

            // The file is loaded as it is, so every composition keeps the id it has in the file.
            var loadedIDs = compositions.Select(composition => composition.ID).ToList();
            Assert.DoesNotContain(Guid.Empty, loadedIDs);
            Assert.Equal(3, loadedIDs.Distinct().Count());
            Assert.Equal(savedIDs, loadedIDs);

            Assert.Same(compositions[1], compositionManager.SelectedItem);
            Assert.Equal(1, compositionManager.ManagerData.SelectedIndex);
        }

        // The project name is not part of a composition. An open restores it from the file too.
        [AvaloniaFact]
        public async Task OpenProject_AFile_RestoresTheProjectName()
        {
            const string projectName = "Saved Project";
            using var temp = TempFolder.Create("openproject");
            var path = temp.PathOf("project.cmix");
            ProjectFixtures.WriteProjectWithName(path, projectName);

            var (_, _, viewModel) = windows.ShowMainWindow();
            var project = viewModel.Project;
            Assert.NotEqual(projectName, project.Name.Value);

            await viewModel.ProjectFile.OpenProjectFromPath(path);
            TestServiceProviderFactory.Pump();

            Assert.Equal(projectName, project.Name.Value);
        }

        // A project folder copied to another place still finds its assets. The file stores the
        // asset paths relative to itself, so the copy loads the files that sit next to it and not
        // the files of the original tree.
        [AvaloniaFact]
        public async Task OpenProject_FromACopiedTree_FindsTheAssetsNextToIt()
        {
            using var treeA = TempFolder.PathOnly("tree-a");
            var rootA = treeA.Path;
            using var treeB = TempFolder.PathOnly("tree-b");
            var rootB = treeB.Path;
            var imagePathA = Path.Combine(rootA, "VJ", "textures", "foo.png");
            var projectPathA = Path.Combine(rootA, "VJ", "compositions", "bar.cmix");
            Directory.CreateDirectory(Path.GetDirectoryName(imagePathA)!);
            Directory.CreateDirectory(Path.GetDirectoryName(projectPathA)!);
            // The asset selector makes an asset only for a file that exists.
            File.WriteAllText(imagePathA, string.Empty);
            ProjectFixtures.WriteProjectWithImage(projectPathA, imagePathA);

            // In the JSON text each backslash of the path is escaped.
            var json = File.ReadAllText(projectPathA);
            Assert.Contains(@"..\\textures\\foo.png", json);

            foreach (var file in Directory.GetFiles(Path.Combine(rootA, "VJ"), "*", SearchOption.AllDirectories))
            {
                var copy = Path.Combine(rootB, Path.GetRelativePath(rootA, file));
                Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
                File.Copy(file, copy);
            }

            var (_, _, viewModel) = windows.ShowMainWindow();
            await viewModel.ProjectFile.OpenProjectFromPath(Path.Combine(rootB, "VJ", "compositions", "bar.cmix"));
            TestServiceProviderFactory.Pump();

            var project = viewModel.Project;

            var composition = (Composition)Assert.Single(project.CompositionManager.ManagerData.Items);
            var layer = (Layer)Assert.Single(composition.LayerManager.ManagerData.Items);
            var entity = (Entity)Assert.Single(layer.ModelEntityManager.ManagerData.Items);
            var image = (Image)Assert.Single(entity.Texture.DiffuseTexture.TextureManager.ManagerData.Items);
            Assert.Equal(Path.Combine(rootB, "VJ", "textures", "foo.png"), image.AssetSelector.FilePath.Value);
            Assert.Equal(AssetKind.Image, Assert.IsType<FileAsset>(image.AssetSelector.Asset).Kind);
        }

        // The selected output is a number. A clone gives every item a new ID and keeps the number.
        [AvaloniaFact]
        public async Task OpenProject_WithDifferentOutputMappingsPerComposition_KeepsEachOnesSelection()
        {
            using var temp = TempFolder.Create("openproject");
            var path = temp.PathOf("project.cmix");
            ProjectFixtures.WriteProjectWithDifferentOutputMappings(path);

            var (_, _, viewModel) = windows.ShowMainWindow();
            var slots = viewModel.Project.OutputMappingManager.Items;

            await viewModel.ProjectFile.OpenProjectFromPath(path);
            TestServiceProviderFactory.Pump();

            var compositions = viewModel.Project.CompositionManager.ManagerData.Items
                .Cast<Composition>().ToList();
            Assert.Equal(2, compositions.Count);
            Assert.Same(slots[1], compositions[0].SelectedOutputMapping);
            Assert.Same(slots[2], compositions[1].SelectedOutputMapping);
        }

        // The output mappings are project data, not composition data. An open restores their
        // names and resolutions from the file into the same nine slot instances.
        // The slots keep their fixed ids, and a composition keeps its saved slot.
        [AvaloniaFact]
        public async Task OpenProject_AFile_RestoresTheOutputMappingNamesAndResolutions()
        {
            using var temp = TempFolder.Create("openproject");
            var path = temp.PathOf("project.cmix");
            ProjectFixtures.WriteProjectWithRenamedOutputMappings(path);

            var (_, _, viewModel) = windows.ShowMainWindow();
            var outputMappingManager = viewModel.Project.OutputMappingManager;
            var slots = outputMappingManager.Items;
            Assert.Equal("Output 4", slots[3].Name.Value);
            var ids = slots.Select(slot => (slot.ID, slot.Name.ID)).ToList();

            await viewModel.ProjectFile.OpenProjectFromPath(path);
            TestServiceProviderFactory.Pump();

            Assert.Equal("LeftWall", slots[3].Name.Value);
            Assert.Equal(3840, slots[3].Resolution.X.Value);
            Assert.Equal(1200, slots[3].Resolution.Y.Value);

            var composition = (Composition)Assert.Single(viewModel.Project.CompositionManager.ManagerData.Items);
            Assert.Same(slots[3], composition.SelectedOutputMapping);

            Assert.Equal(ids, slots.Select(slot => (slot.ID, slot.Name.ID)));
        }

        // The same clone runs for Duplicate Composition, entirely inside one live session, no save
        // or load involved.
        [AvaloniaFact]
        public void DuplicateItem_ACompositionWithANonDefaultOutputMapping_KeepsItOnTheDuplicate()
        {
            var (_, _, viewModel) = windows.ShowMainWindow();
            var compositionManager = viewModel.Project.CompositionManager;
            var slots = viewModel.Project.OutputMappingManager.Items;

            compositionManager.AddItem(typeof(Composition));
            var original = (Composition)compositionManager.SelectedItem;
            original.SelectedOutputMapping = slots[1];
            TestServiceProviderFactory.Pump();

            compositionManager.DuplicateItem(original);
            TestServiceProviderFactory.Pump();

            var duplicate = (Composition)compositionManager.SelectedItem;
            Assert.NotSame(original, duplicate);
            Assert.Same(slots[1], duplicate.SelectedOutputMapping);
        }

        // The push after the open is a sync step. The file is open, so a push failure must not
        // show the "Open Project" message. The footer shows that the file is open.
        [AvaloniaFact]
        public async Task OpenProjectFromPath_WhenThePushFails_KeepsTheOpenAndReportsTheSyncError()
        {
            using var temp = TempFolder.Create("openproject");
            var path = temp.PathOf("project.cmix");
            var (provider, _, viewModel) = windows.ShowMainWindow();
            var peer = provider.GetRequiredService<SyncPeer>();
            try
            {
                ProjectFixtures.WriteProjectWithTextures(path);

                // Port 1 has no server. The peer has a store, and the dispatcher then fails the push.
                peer.IsWriter = true;
                peer.Start(SyncOptions.Defaults with { Port = 1, KeyPrefix = "cmix:test-open-push" });
                peer.IsJoined = true;
                peer.SetDispatcher(_ => throw new InvalidOperationException("The push failed."));

                await viewModel.ProjectFile.OpenProjectFromPath(path);

                Assert.Equal(path, viewModel.ProjectFile.ProjectPath);
                Assert.Equal("The push failed.", peer.ErrorMessage);
                var notice = Assert.IsType<Notice>(provider.GetRequiredService<NoticeLog>().Latest);
                Assert.Equal(NoticeLevel.Info, notice.Level);
                Assert.Equal("Opened project.cmix", notice.Text);
            }
            finally
            {
                peer.SetDispatcher(action => action());
                peer.Dispose();
            }
        }

        [AvaloniaFact]
        public async Task OpenProjectFromPath_ABrokenFile_ShowsTheMessage()
        {
            using var temp = TempFolder.Create("broken");
            var path = temp.PathOf("project.cmix");
            File.WriteAllText(path, "{ this is not a project");
            var (provider, _, viewModel) = windows.ShowMainWindow();

            await viewModel.ProjectFile.OpenProjectFromPath(path);

            var notice = Assert.IsType<Notice>(provider.GetRequiredService<NoticeLog>().Latest);
            Assert.Equal(NoticeLevel.Error, notice.Level);
            Assert.StartsWith($"Open Project: {Path.GetFileName(path)}: ", notice.Text);
            Assert.Null(viewModel.ProjectFile.ProjectPath);
        }

        [AvaloniaFact]
        public async Task OpenProjectFromPath_AfterAFailedOpen_ReplacesTheErrorWithTheInfo()
        {
            using var temp = TempFolder.Create("openproject");
            var brokenPath = temp.PathOf("broken.cmix");
            var path = temp.PathOf("project.cmix");
            File.WriteAllText(brokenPath, "{ this is not a project");
            ProjectFixtures.WriteProjectWithTextures(path);
            var (provider, _, viewModel) = windows.ShowMainWindow();
            var notices = provider.GetRequiredService<NoticeLog>();
            await viewModel.ProjectFile.OpenProjectFromPath(brokenPath);
            Assert.Equal(NoticeLevel.Error, notices.Latest?.Level);

            await viewModel.ProjectFile.OpenProjectFromPath(path);

            var notice = Assert.IsType<Notice>(notices.Latest);
            Assert.Equal(NoticeLevel.Info, notice.Level);
            Assert.Equal("Opened project.cmix", notice.Text);
        }
    }
}
