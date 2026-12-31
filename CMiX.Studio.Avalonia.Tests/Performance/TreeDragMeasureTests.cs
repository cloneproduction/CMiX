// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Views.Tree.Input.Scroll;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures a drag of entries of the tree with the mouse, in the main window: the start, each move, the scroll at the edge, the drop,
// the undo and the redo. A measured part holds the input and the layout that it causes, and no drawing of a frame.
public class TreeDragMeasureTests
{
    private const int SelectedItems = 20;
    private const int WarmUpTurns = 5;

    // The steps of the automatic scroll that follow each other, then the scroll goes on at another part of the tree.
    private const int StepsPerPart = 15;
    private static double[] Parts => [0, 0.5, 1, 0.25, 0.75];

    // The items of a drag. The last one is the pressed one.
    private sealed record Dragged(string Name, IReadOnlyList<IControl> Items);

    // A drop of the items at an index of a list. The index counts the items before they leave their list.
    private sealed class Drop(Dragged dragged, string where, PrefabManager from, PrefabManager to, int index)
    {
        private readonly IReadOnlyList<IControl> fromBefore = [.. from.ManagerData.Items];
        private readonly IReadOnlyList<IControl> toBefore = [.. to.ManagerData.Items];
        private IReadOnlyList<IControl> Items => dragged.Items;

        public string Name => $"{dragged.Name} in {where}";
        public Dragged Dragged => dragged;
        public PrefabManager To => to;
        public int Index => index;

        public void AssertIsBack()
        {
            Assert.Equal(fromBefore, from.ManagerData.Items);
            Assert.Equal(toBefore, to.ManagerData.Items);
        }

        public void AssertIsDone()
        {
            Assert.Equal([.. toBefore.Take(index).Except(Items), .. Items, .. toBefore.Skip(index).Except(Items)], to.ManagerData.Items);
            if (!ReferenceEquals(from, to))
                Assert.Equal(fromBefore.Except(Items), from.ManagerData.Items);
        }
    }

    [MeasureFact]
    public Task Drag_EntriesOfTheTree_WritesTheTimes() => UiThread.Run(() =>
    {
        RunOn(MeasuredProject.Small, actions => ActionMeasure.WarmUp(actions, WarmUpTurns));
        RunOn(MeasuredProject.Medium, actions => ActionMeasure.RunInTurn(actions));
        RunOn(MeasuredProject.Large, actions => ActionMeasure.RunInTurn(actions));
    });

    private static void RunOn(MeasuredProject project, Action<IReadOnlyList<ActionMeasure>> run)
    {
        using var screen = MeasuredScreen.Show(project);
        new Measures(screen, run).Run();
    }

    // The pressed item is in the layer before the last one of the first composition, so each place of a drop is in view.
    private sealed class Measures(MeasuredScreen screen, Action<IReadOnlyList<ActionMeasure>> run)
    {
        private const string OpenTree = "open tree";
        private const string ClosedTree = "closed tree";

        private readonly MeasuredTreeDrag drag = new(screen);
        private readonly PrefabManager stack = screen.Compositions[0].LayerManager;
        private readonly IReadOnlyList<Layer> layers = MeasuredScreen.LayersOf(screen.Compositions[0]);
        private string tree = OpenTree;

        private Layer Source => layers[^2];
        private Layer Next => layers[^1];

        // The entity and the filter hold no items, so their entry is the same after an undo.
        private Dragged Entity => new("an entity", [Source.ModelEntityManager.ManagerData.Items[1]]);
        private Dragged Filter => new("a filter", [Source.TextureModifierManager.ManagerData.Items[0]]);
        private Dragged Layer => new("a layer", [Source]);
        private Dragged Layers => new($"{SelectedLayers.Count} layers", SelectedLayers);

        // The small project has fewer layers.
        private IReadOnlyList<Layer> SelectedLayers => layers.SkipLast(1).TakeLast(SelectedItems).ToList();

        public void Run()
        {
            // The inspector shows an item that does not move.
            screen.Tree.Inspector.Inspect(screen.NodeOf(layers[0]));

            SetOpenEntries();
            screen.Settle();
            MeasureDropAndUndo(new Drop(Entity, "another layer", Source.ModelEntityManager, Next.ModelEntityManager, 0));
            MeasureDrop(new Drop(Filter, "the same layer", Source.TextureModifierManager, Source.TextureModifierManager, 3));
            MeasureMoves(Entity);
            MeasureScroll(Entity);

            tree = ClosedTree;
            SetOpenEntries();
            screen.Settle();
            MeasureDropAndUndo(new Drop(Layer, "the same composition", stack, stack, layers.Count));
            MeasureMoves(Layers);
            // One turn takes seconds, so only the large project measures it, with no redo.
            if (screen.Project == MeasuredProject.Large)
                MeasureDropOfLayersInAnotherComposition();
        }

        // The undo of a move to another list opens the moved entries, so each drag sets the open entries again.
        private void SetOpenEntries()
        {
            if (tree == OpenTree)
                screen.OpenEveryEntry();
            else
                screen.CloseEveryLayer();
        }

        private ActionMeasure Measure(string name, Action<int> prepare, Action act, Action<int> check) =>
            new() { Project = screen.Project.Name, Name = $"{name}, {tree}", Prepare = prepare, Act = _ => act(), Check = check };

        // The press and the first move, until the drag shows.
        private ActionMeasure StartOf(Drop drop) =>
            Measure($"Start the drag of {drop.Dragged.Name}",
                _ =>
                {
                    screen.UndoEverything();
                    AssertIsBack(drop);
                    SetOpenEntries();
                    drag.Ready(drop.Dragged.Items);
                },
                drag.Start,
                _ => Assert.Equal(drop.Dragged.Items, drag.Drag.Nodes.Nodes.Select(node => node.Item)));

        // The release of the button over the place of the drop.
        private ActionMeasure DropOf(Drop drop) =>
            Measure($"Drop {drop.Name}",
                _ =>
                {
                    var place = drag.PlaceAt(drop.To, drop.Index);
                    drag.MoveTo(drag.PointOf(place));
                    Assert.Equal(place, drag.Picked);
                    screen.Settle();
                },
                drag.Release,
                _ => AssertIsDone(drop));

        private ActionMeasure UndoOf(Drop drop) =>
            Measure($"Undo the drop of {drop.Name}", _ => screen.Settle(), screen.Undo, _ => AssertIsBack(drop));

        private ActionMeasure RedoOf(Drop drop) =>
            Measure($"Redo the drop of {drop.Name}", _ => screen.Settle(), screen.Redo, _ => AssertIsDone(drop));

        private void MeasureDrop(Drop drop)
        {
            run([StartOf(drop), DropOf(drop)]);
            TakeBack(drop);
        }

        private void MeasureDropAndUndo(Drop drop)
        {
            run([StartOf(drop), DropOf(drop), UndoOf(drop), RedoOf(drop)]);
            TakeBack(drop);
        }

        private void MeasureDropOfLayersInAnotherComposition()
        {
            var drop = new Drop(Layers, "another composition", stack, screen.Compositions[1].LayerManager, 0);
            run([StartOf(drop), DropOf(drop), UndoOf(drop)]);
            TakeBack(drop);
        }

        // Each move goes to the next place under the pointer. After the last place of the view a new drag starts, so each place is new to the drag.
        private void MeasureMoves(Dragged dragged)
        {
            var places = new Queue<TreePlace>();
            var target = default(Point);
            run([Measure($"Move {dragged.Name} to the next place",
                _ =>
                {
                    if (places.Count == 0)
                    {
                        drag.Ready(dragged.Items);
                        drag.Start();
                        places = new Queue<TreePlace>(drag.PlacesInView());
                    }

                    target = drag.PointOf(places.Peek());
                    screen.Settle();
                },
                () => drag.MoveTo(target),
                _ => Assert.Equal(places.Dequeue(), drag.Picked))]);
            drag.Cancel();
        }

        // The pointer stays at the bottom edge. The timer of the scroll stops, so each call holds one step and not two.
        private void MeasureScroll(Dragged dragged)
        {
            var scroller = screen.View.Scroller;
            drag.Ready(dragged.Items);
            drag.Start();
            drag.MoveTo(scroller.TranslatePoint(new Point(scroller.Bounds.Width / 2, scroller.Bounds.Height - 1), screen.Window)!.Value);
            TestWindows.StopPendingTimers();

            var before = 0.0;
            var step = 0.0;
            run([Measure($"Scroll one step at the edge with {dragged.Name}",
                number =>
                {
                    if (number % StepsPerPart == 0)
                    {
                        var end = scroller.Extent.Height - scroller.Viewport.Height - StepsPerPart * TreeAutoScroll.MaxScrollStep;
                        screen.View.Context.ScrollTo(end * Parts[number / StepsPerPart % Parts.Length]);
                    }

                    screen.Settle();
                    before = scroller.Offset.Y;
                },
                () =>
                {
                    step = screen.View.AutoScroll.ScrollStep();
                    TestServiceProviderFactory.Pump();
                },
                _ =>
                {
                    Assert.True(step > 0);
                    Assert.Equal(before + step, scroller.Offset.Y, 3);
                })]);
            drag.Cancel();
        }

        private void AssertIsDone(Drop drop)
        {
            drop.AssertIsDone();
            screen.AssertShowsTheProject();
        }

        private void AssertIsBack(Drop drop)
        {
            drop.AssertIsBack();
            screen.AssertShowsTheProject();
        }

        private void TakeBack(Drop drop)
        {
            screen.UndoEverything();
            AssertIsBack(drop);
            screen.Settle();
        }
    }
}
