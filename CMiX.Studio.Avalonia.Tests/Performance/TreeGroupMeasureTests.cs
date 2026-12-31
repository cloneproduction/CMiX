// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures the group of 20 selected layers with the command of the key, and its undo, in the main window. Every layer is closed before the group.
// Before the group the inspector shows the composition, then the new group. A measured part holds the layout, and no drawing of a frame.
public class TreeGroupMeasureTests
{
    private const int WarmUpTurns = 3;

    // The small project has fewer layers.
    private const int GroupedLayers = 20;

    [MeasureFact]
    public Task Group_LayersOfTheTree_WritesTheTimes() => UiThread.Run(() =>
    {
        RunOn(MeasuredProject.Small, actions => ActionMeasure.WarmUp(actions, WarmUpTurns));
        // One turn takes more than a second, so only the large project measures it.
        RunOn(MeasuredProject.Large, actions => ActionMeasure.RunInTurn(actions));
    });

    private static void RunOn(MeasuredProject project, Action<IReadOnlyList<ActionMeasure>> run)
    {
        using var screen = MeasuredScreen.Show(project);
        new Measures(screen, run).Run();
    }

    private sealed class Measures(MeasuredScreen screen, Action<IReadOnlyList<ActionMeasure>> run)
    {
        private readonly Composition composition = screen.Compositions[0];
        private readonly PrefabManager stack = screen.Compositions[0].LayerManager;
        private readonly IReadOnlyList<Layer> layers = MeasuredScreen.LayersOf(screen.Compositions[0]);

        private ActionMeasure Measure(string name, Action<int> prepare, Action act, Action<int> check) =>
            new() { Project = screen.Project.Name, Name = name, Prepare = prepare, Act = _ => act(), Check = check };

        // The first layer stays out of the group.
        public void Run()
        {
            var grouped = layers.Skip(1).Take(GroupedLayers).ToList();
            run(
            [
                Measure($"Group {grouped.Count} layers",
                    _ =>
                    {
                        // The undo of a group opens its layers.
                        screen.Tree.Inspector.Inspect(screen.NodeOf(composition));
                        screen.CloseEveryLayer();
                        Select(grouped);
                    },
                    () => screen.Run(screen.Tree.ItemCommands.GroupItemsByKeyCommand),
                    _ =>
                    {
                        var group = Assert.IsType<Composition>(Assert.Single(stack.ManagerData.Items.Except(layers)));
                        Assert.Equal([layers[0], group, .. layers.Skip(1).Except(grouped)], stack.ManagerData.Items);
                        Assert.Equal(grouped, group.LayerManager.ManagerData.Items);
                        Assert.Same(screen.NodeOf(group), screen.Tree.Selection.SelectedNode);
                        Assert.Same(screen.NodeOf(group), screen.Tree.Inspector.InspectedNode);
                        screen.AssertShowsTheProject();
                    }),
                .. ActionMeasure.InTwoParts(screen.Project.Name, $"Undo the group of {grouped.Count} layers",
                    _ => screen.Settle(),
                    () => MeasuredScreen.Execute(screen.ViewModel.UndoCommand),
                    _ => AssertIsBack()),
            ]);
        }

        // A click on the first layer, then a Shift click on the last one, which has the focus.
        private void Select(IReadOnlyList<Layer> items)
        {
            new MeasuredTreeAdd(screen).Select(items[^1]);
            screen.Tree.Selection.SelectByClick(screen.NodeOf(items[0]));
            screen.Tree.Selection.SelectRange(screen.NodeOf(items[^1]), screen.View.Entries.ShownNodes());
            TestServiceProviderFactory.Pump();
            Assert.Equal(items, screen.Tree.Selection.SelectedNodes.Select(node => node.Item));
            screen.UndoManager.Clear();
            screen.Settle();
        }

        private void AssertIsBack()
        {
            Assert.Equal(layers, stack.ManagerData.Items);
            screen.AssertShowsTheProject();
        }
    }
}
