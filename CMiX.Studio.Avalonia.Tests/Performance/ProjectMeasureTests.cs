// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures the parts of an open and of a save of a project, in the order of the Studio. Each open is on top of an open project of the same size.
// The Studio reads and writes the file on a background task. The other parts run on the UI thread. No part holds the drawing of a frame.
public class ProjectMeasureTests
{
    private const int WarmUpTurns = 5;
    private const int OpensOfTheSeries = 10;

    [MeasureFact]
    public Task Open_ProjectsUpTo200Layers_WritesTheTimes() => UiThread.Run(() =>
    {
        RunOn(MeasuredProject.Small, actions => ActionMeasure.WarmUp(actions, WarmUpTurns));
        RunOn(MeasuredProject.Small, actions => ActionMeasure.RunInTurn(actions));
        RunOn(MeasuredProject.Medium, actions => ActionMeasure.RunInTurn(actions));
        RunOn(MeasuredProject.Large, actions => ActionMeasure.RunInTurn(actions));
    });

    [MeasureFact]
    public Task Open_AProjectOf500Layers_WritesTheTimes() => UiThread.Run(() =>
    {
        RunOn(MeasuredProject.Small, actions => ActionMeasure.WarmUp(actions, WarmUpTurns));
        RunOn(MeasuredProject.VeryLarge, actions => ActionMeasure.RunInTurn(actions));
    });

    private static void RunOn(MeasuredProject project, Action<IReadOnlyList<ActionMeasure>> run)
    {
        using var folder = TempFolder.Create("projectmeasure");
        using var screen = MeasuredScreen.Show(project);
        run(new Measures(screen, folder).All());
    }

    private sealed class Measures(MeasuredScreen screen, TempFolder folder)
    {
        private readonly MeasuredProject project = screen.Project;
        private readonly string path = screen.Project.Save(folder.Path);
        private readonly string savedPath = folder.PathOf("saved.cmix");
        private readonly ProjectModel smallModel = ModelOf(MeasuredProject.Small);

        private ProjectModel model = null!;
        private IServiceProvider withNoWindow = null!;

        private ProjectSession Session => screen.Provider.GetRequiredService<ProjectSession>();
        private UnsavedChanges UnsavedChanges => screen.Provider.GetRequiredService<UnsavedChanges>();

        // One turn opens the project and saves it. A save makes a fingerprint too, as the open does.
        public IReadOnlyList<ActionMeasure> All() =>
        [
            Measure("Open: read the file", () => { },
                () => model = ProjectSerializer.Load(path),
                () => Assert.Equal(project.Layers, LayersIn(model))),

            Measure("Open: build the objects, no window",
                () =>
                {
                    withNoWindow = TestServiceProviderFactory.Create();

                    // The first layers of a provider take longer, so a small project opens and closes before.
                    var session = withNoWindow.GetRequiredService<ProjectSession>();
                    session.LoadProject(smallModel);
                    session.ClearAll();
                },
                () => withNoWindow.GetRequiredService<ProjectSession>().LoadProject(model),
                () => Assert.Equal(project.Layers, LayersOf(withNoWindow))),

            Measure("Open: build the tree, no window", () => { },
                () => withNoWindow.GetRequiredService<ProjectTree>(),
                () => Assert.Equal(project.Layers, LayerNodesOf(withNoWindow.GetRequiredService<ProjectTree>()))),

            Measure("Open: close the old project, build the objects and the tree, in the window", screen.Settle,
                () => Session.LoadProject(model),
                () => Assert.Equal(project.Layers, LayersOf(screen.Provider))),

            Measure("Open: show the project in the window", () => { }, TestServiceProviderFactory.Pump, screen.AssertShowsTheProject),

            Measure("Open: the fingerprint of the opened project", () => { },
                UnsavedChanges.MarkSaved,
                () => Assert.False(UnsavedChanges.HasChanges)),

            Measure("Save: copy the project", screen.Settle,
                () => model = Session.CaptureProject(),
                () => Assert.Equal(project.Layers, LayersIn(model))),

            Measure("Save: write the file", () => File.Delete(savedPath),
                () => ProjectSerializer.Save(model, savedPath),
                () => Assert.Equal(new FileInfo(path).Length, new FileInfo(savedPath).Length)),
        ];

        private ActionMeasure Measure(string name, Action prepare, Action act, Action check) =>
            new() { Project = project.Name, Name = name, Prepare = _ => prepare(), Act = _ => act(), Check = _ => check() };
    }

    private static ProjectModel ModelOf(MeasuredProject project)
    {
        using var folder = TempFolder.Create("projectmeasure");
        return ProjectSerializer.Load(project.Save(folder.Path));
    }

    private static int LayersIn(ProjectModel model) =>
        model.CompositionManager.ManagerData.Items.Cast<CompositionModel>().Sum(composition => composition.LayerManager.ManagerData.Items.Count);

    private static int LayersOf(IServiceProvider provider) =>
        provider.GetRequiredService<Project>().CompositionManager.ManagerData.Items.Cast<Composition>().Sum(composition => composition.LayerManager.ManagerData.Items.Count);

    private static int LayerNodesOf(ProjectTree tree) => TreeWalk.AllEntries(tree.Roots).Count(node => node.Item is Layer);

    // Two large projects take turns, so each open is on top of another project. A leak shows as a growth of the memory.
    [MeasureFact]
    public Task Open_ALargeProjectOnTopTenTimes_WritesTheTimesAndTheMemory() => UiThread.Run(() =>
    {
        RunOn(MeasuredProject.Small, actions => ActionMeasure.WarmUp(actions, WarmUpTurns));

        using var first = TempFolder.Create("projectmeasure");
        using var second = TempFolder.Create("projectmeasure");
        string[] paths = [MeasuredProject.Large.Save(first.Path), MeasuredProject.Large.Save(second.Path)];

        using var screen = MeasuredScreen.Show(MeasuredProject.Large);
        var lines = new List<string> { "Open\tMs\tManaged MB after a full collection\tOld compositions in memory", LineOf(0, TimeSpan.Zero, []) };
        var old = new List<WeakReference>();
        for (var open = 1; open <= OpensOfTheSeries; open++)
        {
            old.AddRange(WeakCompositionsOf(screen));
            var time = OpenOnTop(screen, paths[open % 2]);
            screen.AssertShowsTheProject();
            screen.Settle();
            lines.Add(LineOf(open, time, old));
        }

        File.WriteAllLines(MemoryFile, lines);
    });

    // The parts of an open that the UI thread runs.
    private static TimeSpan OpenOnTop(MeasuredScreen screen, string path)
    {
        var session = screen.Provider.GetRequiredService<ProjectSession>();
        var unsavedChanges = screen.Provider.GetRequiredService<UnsavedChanges>();
        var model = ProjectSerializer.Load(path);

        var start = Stopwatch.GetTimestamp();
        session.LoadProject(model);
        unsavedChanges.MarkSaved();
        TestServiceProviderFactory.Pump();
        return Stopwatch.GetElapsedTime(start);
    }

    // No local of the test keeps an old composition alive.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static IReadOnlyList<WeakReference> WeakCompositionsOf(MeasuredScreen screen) =>
        screen.Compositions.Select(composition => new WeakReference(composition)).ToList();

    private static string LineOf(int open, TimeSpan time, IReadOnlyList<WeakReference> old)
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var megabytes = GC.GetTotalMemory(forceFullCollection: true) / 1024.0 / 1024.0;
        return string.Create(CultureInfo.InvariantCulture, $"{open}\t{time.TotalMilliseconds:F0}\t{megabytes:F1}\t{old.Count(composition => composition.IsAlive)}");
    }

    // Next to the result file of the same run.
    private static string MemoryFile
    {
        get
        {
            var measure = new ActionMeasure { Project = MeasuredProject.Large.Name, Name = "Open", Act = _ => { } };
            return measure.ResultFile.Replace("measures-", "memory-");
        }
    }
}
