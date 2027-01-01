// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Persistence;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tempo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.UI.Controls.Curves;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// The main window with a large project and another Studio on the same store. It plays the frames of a scene, one after the other.
// The time of a frame holds the tick of the beats, one step of each action, the messages of the store and one layout. The drawing, the
// work of the other Studio, the checks and the waits for the other threads are not in it.
internal sealed class MixedLoad : IDisposable
{
    private readonly MeasuredSync sync;
    private readonly BeatAnimations beats;
    private readonly MeasuredErrors errors;
    private readonly List<string> arrived = [];
    private readonly int modulators;
    private FrameMeasure? measure;

    private MixedLoad(MeasuredScreen screen, MeasuredSync sync, MeasuredOtherStudio other, int modulators, MeasuredErrors errors)
    {
        Screen = screen;
        this.sync = sync;
        Other = other;
        this.modulators = modulators;
        this.errors = errors;
        Inspector = screen.Inspector;
        beats = screen.Provider.GetRequiredService<BeatAnimations>();
        beats.Attach();
    }

    public MeasuredScreen Screen { get; }

    public MeasuredOtherStudio Other { get; }

    // Kept, because a search of it in a window with many modulators is slow.
    public PanelInspector Inspector { get; }

    // The filter with the modulators. A removal and its undo give a new object.
    public Blur ModulatedFilter => Screen.Compositions[0].LayerManager.ManagerData.Items.Cast<Layer>().First().TextureModifierManager.ManagerData.Items.OfType<Blur>().First();

    public static MixedLoad Show(MeasuredProject project, int modulators, MeasuredErrors errors)
    {
        var store = new InMemorySyncStore();
        var screen = MeasuredScreen.Show(project, services =>
        {
            MeasuredSync.UseStore(services, store);
            MeasuredSyncTarget.Use(services);
        });
        var filter = MeasuredScreen.LayersOf(screen.Compositions[0])[0].TextureModifierManager.ManagerData.Items.OfType<Blur>().First();
        for (var i = 0; i < modulators; i++)
            filter.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        screen.UndoManager.Clear();

        // A delay that is longer than a scene keeps the copy after a value out of it. The copy after an add or a removal has no delay.
        var sync = MeasuredSync.StartOnQueue(screen.Provider, store, TimeSpan.FromHours(1));
        var load = new MixedLoad(screen, sync, MeasuredOtherStudio.Join(store), modulators, errors);
        screen.OpenEveryEntry();
        screen.Tree.Inspector.Inspect(screen.NodeOf(load.ModulatedFilter));
        load.Settle();
        return load;
    }

    // Plays the cycles of a scene. A cycle that throws ends, and the next one starts.
    public void Play(FrameMeasure scene, int cycles, Action<int> playCycle)
    {
        errors.Place = $"{scene.Scene}, before the first frame";
        FillTheUndoHistories();
        Settle();
        var before = Memory();
        var fingerprint = Fingerprint();

        measure = scene;
        Screen.Provider.GetRequiredService<MeasuredSyncTarget>().Measure = scene;
        for (var cycle = 0; cycle < cycles; cycle++)
        {
            scene.StartCycle();
            try
            {
                playCycle(cycle);
            }
            catch (Exception exception)
            {
                errors.Add($"Cycle {cycle} ended at once: {exception.GetType().Name} {exception.Message.Split('\n')[0].Trim()}");
            }

            TakeBack();
            CheckTheModulatorsMove();
        }

        Screen.Provider.GetRequiredService<MeasuredSyncTarget>().Measure = null;
        measure = null;
        errors.Place = $"{scene.Scene}, after the last frame";
        CatchUpBoth();
        Settle();
        MemoryAtTheStart = before;
        MemoryAtTheEnd = Memory();
        CompareTheStudios();
        if (Fingerprint() != fingerprint)
            errors.Add("The scene takes back each of its edits, but the project is not as it was at the start");
    }

    public LoadMemory MemoryAtTheStart { get; private set; }

    public LoadMemory MemoryAtTheEnd { get; private set; }

    // An edit of the other Studio before the next frame. Its messages come in that frame.
    public void OtherStudio(string name, Action edit)
    {
        Other.CatchUp();
        edit();
        Other.CatchUp();
        arrived.Add(name);
    }

    public void Frame(params FrameAction[] actions)
    {
        var scene = measure!;
        var messages = arrived.Count == 0 ? "take the messages" : $"take the messages ({string.Join(" and ", arrived)})";
        arrived.Clear();
        errors.Place = $"{scene.Scene}, frame {scene.Frames.Count}: {string.Join(", ", actions.Select(action => action.Name).Append(messages))}";

        // The step of the frame does the work of the timers.
        TestWindows.StopPendingTimers();
        try
        {
            scene.Step("tick the beats", beats.Tick);
            foreach (var action in actions)
                scene.Step(action.Name, action.Act);
            scene.Step(messages, () => sync.CatchUp(scene.Wait));
            scene.Step("layout", TestServiceProviderFactory.Pump);
        }
        finally
        {
            scene.EndFrame();
        }

        Settle();
        Check();
    }

    // A fresh drawing for the hit test of the next input.
    public void Settle()
    {
        Screen.Settle();
        TestWindows.StopPendingTimers();
    }

    public void Error(string text) => errors.Add(text);

    public void Check(string text, Action check) => errors.Check(text, check);

    public bool IsInTheTree(TreeNode node) => ReferenceEquals(node, TreeWalk.NearestInTree(node)) && Screen.Tree.Roots.Contains(TreeWalk.ParentsOf(node).Prepend(node).Last());

    public bool IsInTheProject(IControl item) => TreeWalk.FindNode(Screen.Tree.Roots, node => ReferenceEquals(node.Item, item)) is not null;

    // No undo step holds an item after it, so the memory is the memory of the two projects.
    public LoadMemory MemoryWithNoUndoSteps()
    {
        CatchUpBoth();
        Screen.UndoManager.Clear();
        Other.UndoManager.Clear();
        Settle();
        return Memory();
    }

    public void Dispose()
    {
        Other.Dispose();
        sync.Dispose();
        Screen.Dispose();
    }

    private void Check()
    {
        if (sync.Error.Length > 0)
            Error($"The sync shows an error: {sync.Error}");
        if (Other.Error.Length > 0)
            Error($"The sync of the other Studio shows an error: {Other.Error}");
        if (!sync.IsJoined || !Other.IsJoined)
            Error("A Studio left the sync");

        CheckTheInspector();
        // The entries of a drag show the place of the drop, not the project.
        if (!Screen.Tree.Drag.IsDragging)
            Check("The tree does not show the project", Screen.AssertShowsTheProject);

        Other.CatchUp();
        if (!LayerIdsOf(Screen.ViewModel.Project).SequenceEqual(LayerIdsOf(Other.Project)))
            Error("The two Studios have other layers, or another order of the layers");
    }

    private void CheckTheInspector()
    {
        var shown = Inspector.FindControl<ContentControl>("editor")!.Content;
        if (!ReferenceEquals(shown, Screen.Tree.Inspector.InspectedNode?.InspectorContent))
            Error("The inspector does not show the inspected item");
        if (Screen.Tree.Inspector.InspectedNode is { } node && !IsInTheTree(node))
            Error($"The inspector shows a removed {node.Item?.GetType().Name}");
    }

    private void CheckTheModulatorsMove()
    {
        var graphs = Inspector.GetVisualDescendants().OfType<EditorCurve>().Where(graph => graph.IsEffectivelyVisible).ToList();
        var before = graphs.Select(graph => graph.Playhead).ToList();
        beats.Tick();
        TestServiceProviderFactory.Pump();
        var moved = graphs.Zip(before).Count(graph => graph.First.Playhead != graph.Second);
        if (moved != modulators)
            Error($"The inspector shows {graphs.Count} modulators and {moved} of them move, after a cycle that must show {modulators}");
    }

    private static IEnumerable<Guid> LayerIdsOf(Project project) =>
        project.CompositionManager.ManagerData.Items.Cast<Composition>().SelectMany(composition => composition.LayerManager.ManagerData.Items.Select(layer => layer.ID));

    // A cycle that ended early leaves its removals.
    private void TakeBack()
    {
        arrived.Clear();
        while (Other.HasRemovals)
            Other.UndoRemoval();
        CatchUpBoth();
        TestServiceProviderFactory.Pump();
    }

    private void CatchUpBoth()
    {
        Other.CatchUp();
        sync.CatchUp(wait => wait());
        Other.CatchUp();
        TestServiceProviderFactory.Pump();
    }

    // Both Studios keep 128 steps. The histories are full before the first reading of the memory, so a growth is not the history.
    private void FillTheUndoHistories()
    {
        var composition = Screen.Compositions[^1];
        while (Screen.UndoManager.StepCount < UndoManager.MaxSteps)
        {
            composition.LayerManager.Edits.AddItem(typeof(Layer));
            composition.LayerManager.Edits.RemoveItem(composition.LayerManager.ManagerData.Items[^1]);
        }

        CatchUpBoth();
        while (Other.UndoManager.StepCount < UndoManager.MaxSteps)
            Other.Remove(Other.AddLayer(composition, composition.LayerManager.ManagerData.Items.Count));
        CatchUpBoth();
    }

    private string Fingerprint() => ProjectStateHash.ComputeWithoutSelection(Screen.ViewModel.Project);

    // The other Studio takes the project of the store again after a difference, so the next scene starts with the same project.
    private void CompareTheStudios()
    {
        var project = Screen.ViewModel.Project;
        if (ProjectStateHash.Compute(project) == ProjectStateHash.Compute(Other.Project))
            return;

        var kind = Fingerprint() == ProjectStateHash.ComputeWithoutSelection(Other.Project) ? "another selection" : "another project";
        Error($"At the end the other Studio has {kind}: {ProjectDifference.Of(project, Other.Project)}");
        Other.Pull();
    }

    private static double MegabytesOf(long bytes) => bytes / 1024.0 / 1024.0;

    private LoadMemory Memory()
    {
        GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var store = sync.Store.Entries.Sum(entry => entry.Envelope.LongLength) + sync.Store.ReadSnapshotAsync().Result.Model.LongLength;
        return new LoadMemory(MegabytesOf(GC.GetTotalMemory(forceFullCollection: true)), MegabytesOf(store));
    }
}
