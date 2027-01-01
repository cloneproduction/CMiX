// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures Load from engine, with the store in memory. The open project has the size of the project in the store, and other items.
// The whole time is from the click until the new project shows. The longest stop is the longest work of the UI thread with no pause in it.
// The Studio reads the project of the store on another thread. No part holds the drawing of a frame.
public class ProjectPullMeasureTests
{
    private const int WarmUpPulls = 3;

    [MeasureFact]
    public Task Pull_FromTheEngine_WritesTheTimes() => UiThread.Run(() =>
    {
        RunOn(MeasuredProject.Small, measures => measures.WarmUp(WarmUpPulls));
        RunOn(MeasuredProject.Medium, measures => measures.Run(10));
        RunOn(MeasuredProject.Large, measures => measures.Run(5));
    });

    private static void RunOn(MeasuredProject project, Action<Measures> run)
    {
        using var folder = TempFolder.Create("pullmeasure");
        var store = new InMemorySyncStore();
        using var screen = MeasuredScreen.Show(project, services =>
        {
            MeasuredSync.UseStore(services, store);
            MeasuredSyncTarget.Use(services);
        });
        using var measures = new Measures(screen, store, project.Save(folder.Path));
        run(measures);
    }

    private sealed class Measures : IDisposable
    {
        private readonly MeasuredScreen screen;
        private readonly InMemorySyncStore store;
        private readonly string path;
        private readonly ProjectModel openedModel;
        private readonly MeasuredInspector inspector;
        private readonly string pulledProject;
        private MeasuredSync? sync;

        // The store takes the first project of the screen, as an engine shows it.
        public Measures(MeasuredScreen screen, InMemorySyncStore store, string path)
        {
            this.screen = screen;
            this.store = store;
            this.path = path;
            openedModel = ProjectSerializer.Load(path);
            inspector = new MeasuredInspector(screen);
            pulledProject = Fingerprint();
            MeasuredSync.Start(screen.Provider, store, TimeSpan.FromHours(1)).Dispose();
        }

        private MeasuredSyncTarget Target => screen.Provider.GetRequiredService<MeasuredSyncTarget>();
        private ProjectFile ProjectFile => screen.Provider.GetRequiredService<ProjectFile>();

        public void WarmUp(int pulls) => ActionMeasure.WarmUp([Pull(NewScene("Warm up"), NewScene("Warm up"))], pulls);

        public void Run(int pulls)
        {
            WarmUp(1);
            var stops = NewScene("Load from engine, the longest stop of each load");
            var allTurns = NewScene("Load from engine, all the work of the UI thread");
            Pull(stops, allTurns).RunWithNoWarmUp(pulls);
            Assert.Equal(pulls, stops.Frames.Count);
            stops.Write();
            allTurns.Write();
        }

        public void Dispose() => sync?.Dispose();

        private FrameMeasure NewScene(string name)
        {
            var scene = new FrameMeasure { Project = screen.Project.Name, Scene = name };
            scene.StartCycle();
            return scene;
        }

        private ActionMeasure Pull(FrameMeasure stops, FrameMeasure allTurns)
        {
            FrameMeasure turns = null!;
            return new ActionMeasure
            {
                Project = screen.Project.Name,
                Name = "Load from engine, the whole time",
                Prepare = _ =>
                {
                    OpenTheOtherProject();
                    turns = NewScene("One load");
                    Target.Measure = turns;
                },
                Act = _ => sync!.PullWith(screen.ViewModel.Preferences.Sync.PullCommand, turns),
                Check = _ =>
                {
                    Target.Measure = null;
                    AssertShowsThePulledProject();
                    Assert.Single(turns.Frames.SelectMany(turn => turn.Steps), step => step.Name == MeasuredSyncTarget.ReplaceStep);

                    // The click or the replacement of the project is the longest stop.
                    stops.Add(turns.Frames.MaxBy(turn => turn.Cost.Time)!);
                    foreach (var turn in turns.Frames)
                        allTurns.Add(turn);
                },
            };
        }

        // The operator opened a file and saved it, then the peer started and found another project in the store.
        private void OpenTheOtherProject()
        {
            sync?.Dispose();
            screen.Provider.GetRequiredService<ProjectSession>().LoadProject(openedModel);
            screen.Provider.GetRequiredService<UnsavedChanges>().MarkSaved();
            ProjectFile.ProjectPath = path;
            sync = MeasuredSync.StartNotInSync(screen.Provider, store);
            screen.CloseEveryLayer();
            inspector.Show(MeasuredScreen.LayersOf(screen.Compositions[0])[0]);
            screen.Provider.GetRequiredService<UnsavedChanges>().MarkSaved();
            Assert.NotEqual(pulledProject, Fingerprint());
        }

        private void AssertShowsThePulledProject()
        {
            Assert.Equal(pulledProject, Fingerprint());
            Assert.True(sync!.IsJoined);
            Assert.Empty(sync.Error);
            Assert.Null(ProjectFile.ProjectPath);
            Assert.Equal(screen.Compositions, screen.Tree.Roots.Select(root => root.Item).OfType<Composition>());
            Assert.Equal(screen.Project.Layers, TreeWalk.AllEntries(screen.Tree.Roots).Count(node => node.Item is Layer));
            screen.AssertShowsTheProject();
        }

        private string Fingerprint() => ProjectStateHash.ComputeWithoutSelection(screen.ViewModel.Project);
    }
}
