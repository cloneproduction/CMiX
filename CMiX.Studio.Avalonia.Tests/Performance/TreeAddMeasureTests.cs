// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures an add of an item to the tree, in the main window: the pick in the open Add menu, until the new item shows in the tree and
// in the inspector. Then the removal with the Delete key and its undo. Before an add the inspector shows an item of another kind,
// but in a series it shows the item of the add before. The measured part holds the layout, and no drawing of a frame.
public class TreeAddMeasureTests
{
    private const int WarmUpTurns = 3;

    // The adds of a long series that one line holds, and the adds before the last line of the series.
    private const int AddsPerLine = 10;
    private const int AddsBeforeTheLast = 40;

    // One add: the entry that is selected before the menu opens, and the place where the new item goes.
    private sealed record Added(string Name, Type Type, string Search, IControl Target, PrefabManager List, int Index);

    [MeasureFact]
    public Task Add_ItemsToTheTree_WritesTheTimes() => UiThread.Run(() =>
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

    private sealed class Measures(MeasuredScreen screen, Action<IReadOnlyList<ActionMeasure>> run)
    {
        private const string OpenTree = "open tree";
        private const string ClosedTree = "closed tree";

        private readonly MeasuredTreeAdd add = new(screen);
        private readonly PrefabManager stack = screen.Compositions[0].LayerManager;
        private readonly IReadOnlyList<Layer> layers = MeasuredScreen.LayersOf(screen.Compositions[0]);
        private string tree = ClosedTree;

        private int MiddleIndex => layers.Count / 2;
        private Layer Middle => layers[MiddleIndex];
        private PrefabManager Entities => Middle.ModelEntityManager;
        private PrefabManager Filters => Middle.TextureModifierManager;
        private Wave Wave => Filters.ManagerData.Items.OfType<Wave>().Single();

        // A new layer goes over the selected layer. In a selected composition it is the first one. Another item goes under
        // the selected item.
        private Added LayerAtTheTop => new("a layer at the top", typeof(Layer), "scene", screen.Compositions[0], stack, 0);
        private Added LayerInTheMiddle => new("a layer in the middle", typeof(Layer), "scene", Middle, stack, MiddleIndex);
        private Added LayerAtTheEnd => new("a layer at the end", typeof(Layer), "scene", layers[^1], stack, layers.Count - 1);
        private Added EntityUnderAnother => new("an entity under another one", typeof(Entity), "entity", Entities.ManagerData.Items[0], Entities, 1);
        private Added FilterUnderAnother => new("a filter under another one", typeof(Blur), "blur", Filters.ManagerData.Items[0], Filters, 1);

        public void Run()
        {
            MeasureAdd(LayerInTheMiddle);

            // The preparation of a call takes longer than the call, so each other case has one project.
            if (screen.Project == MeasuredProject.Medium)
            {
                MeasurePartOfSeries("Add 50 layers one after the other, the first 10", 0);
                MeasurePartOfSeries("Add 50 layers one after the other, the last 10", AddsBeforeTheLast);
            }
            else
            {
                MeasureTheOtherItems();
            }
        }

        private void MeasureTheOtherItems()
        {
            MeasureAdd(LayerAtTheTop);
            MeasureAdd(LayerAtTheEnd);
            MeasureRemoveLayer();

            tree = OpenTree;
            MeasureAdd(EntityUnderAnother);
            MeasureAdd(FilterUnderAnother);
            MeasureAddModulator();
        }

        private ActionMeasure Measure(string name, Action<int> prepare, Action act, Action<int> check) =>
            new() { Project = screen.Project.Name, Name = $"{name}, {tree}", Prepare = prepare, Act = _ => act(), Check = check };

        // The project as it was at the start, with the open entries of this measure. The inspector shows the composition, which is always there.
        private void Reset()
        {
            screen.Tree.Inspector.Inspect(screen.NodeOf(screen.Compositions[0]));
            screen.UndoEverything();
            if (tree == OpenTree)
                screen.OpenEveryEntry();
            else
                screen.CloseEveryLayer();
        }

        // A selection is an undo step too. The undo history starts after it, so a reset keeps the target selected and the tree does not jump.
        private void StartFrom(IControl target)
        {
            Reset();
            add.Select(target);
            screen.UndoManager.Clear();
        }

        private void MeasureAdd(Added added)
        {
            StartFrom(added.Target);
            IReadOnlyList<IControl> before = [.. added.List.ManagerData.Items];
            run([Measure($"Add {added.Name}",
                _ =>
                {
                    Reset();
                    Assert.Equal(before, added.List.ManagerData.Items);
                    add.Select(added.Target);
                    add.OpenMenu(added.Search, added.Type);
                },
                add.Enter,
                _ =>
                {
                    add.AssertMenuIsClosed();
                    AssertIsAdded(added.List, before, added.Index, added.Type);
                })]);
        }

        // Each add of a series starts from the item of the add before. One line holds the first adds, the other one the adds after many.
        private void MeasurePartOfSeries(string name, int addsBefore)
        {
            var countBefore = layers.Count + addsBefore;
            StartFrom(Middle);
            for (var i = 0; i < addsBefore; i++)
                AddLayer();

            IReadOnlyList<IControl> before = [];
            run([Measure(name,
                number =>
                {
                    if (number % AddsPerLine == 0)
                    {
                        while (stack.ManagerData.Items.Count > countBefore)
                            screen.Undo();
                    }

                    Assert.Equal(countBefore + number % AddsPerLine, stack.ManagerData.Items.Count);
                    before = [.. stack.ManagerData.Items];
                    add.OpenMenu("scene", typeof(Layer));
                },
                add.Enter,
                _ => AssertIsAdded(stack, before, MiddleIndex, typeof(Layer)))]);
        }

        private void AddLayer()
        {
            add.OpenMenu("scene", typeof(Layer));
            add.Enter();
        }

        private void MeasureAddModulator()
        {
            StartFrom(Wave);
            var modulators = Wave.ModulatorManager;
            var count = modulators.ManagerData.Items.Count;
            run([Measure("Add a modulator to the inspected filter",
                _ =>
                {
                    Reset();
                    Assert.Equal(count, modulators.ManagerData.Items.Count);
                    add.Select(Wave);
                    screen.Tree.Inspector.Inspect(screen.NodeOf(Wave));
                    screen.Settle();
                    add.OpenModulatorPanel(modulators, typeof(LFOModulator));
                },
                add.Click,
                _ =>
                {
                    Assert.Equal(count + 1, modulators.ManagerData.Items.Count);
                    Assert.IsType<LFOModulator>(modulators.ManagerData.Items[^1]);
                    screen.AssertShowsTheProject();
                })]);
        }

        // The Delete key, then the undo of Ctrl+Z. The layer holds the items that the project gave it, and the inspector shows it.
        private void MeasureRemoveLayer()
        {
            StartFrom(Middle);
            IReadOnlyList<IControl> before = [.. stack.ManagerData.Items];
            var item = Middle;
            run(
            [
                Measure("Remove a layer",
                    _ =>
                    {
                        Reset();
                        screen.Tree.Inspector.Inspect(screen.NodeOf(item));
                        add.Select(item);
                    },
                    () =>
                    {
                        screen.Input.PressKey(Key.Delete, PhysicalKey.Delete);
                        TestServiceProviderFactory.Pump();
                    },
                    _ =>
                    {
                        Assert.Equal(before.Where(other => !ReferenceEquals(other, item)), stack.ManagerData.Items);
                        screen.AssertShowsTheProject();
                    }),
                Measure("Undo the removal of a layer",
                    _ => screen.Settle(),
                    screen.Undo,
                    _ =>
                    {
                        Assert.Equal(before, stack.ManagerData.Items);
                        screen.AssertShowsTheProject();
                    }),
            ]);
        }

        // One new item at the index. The others stay. It is selected, inspected and shown.
        private void AssertIsAdded(PrefabManager list, IReadOnlyList<IControl> before, int index, Type type)
        {
            var item = Assert.Single(list.ManagerData.Items.Except(before));
            Assert.IsType(type, item);
            Assert.Equal(index, list.ManagerData.Items.IndexOf(item));
            Assert.Equal(before, list.ManagerData.Items.Where(other => !ReferenceEquals(other, item)));

            var node = screen.NodeOf(item);
            Assert.Same(node, screen.Tree.Selection.SelectedNode);
            Assert.Same(node, screen.Tree.Inspector.InspectedNode);
            Assert.NotNull(screen.View.Entries.EntryOf(node));
            screen.AssertShowsTheProject();
        }
    }
}
