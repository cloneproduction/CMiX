// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures a layer that moves down ten times, one place at a time, and then to the top, in the main window with every entry open.
// The commands are those of the keys. The inspector shows the composition. A measured part holds the layout, and no drawing of a frame.
public class TreeMoveMeasureTests
{
    private const int WarmUpTurns = 3;

    // The small project has fewer layers.
    private const int MovesDown = 10;

    [MeasureFact]
    public Task Move_ALayerOfTheTree_WritesTheTimes() => UiThread.Run(() =>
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
        private readonly Composition composition = screen.Compositions[0];
        private readonly PrefabManager stack = screen.Compositions[0].LayerManager;
        private readonly IReadOnlyList<Layer> layers = MeasuredScreen.LayersOf(screen.Compositions[0]);

        private ActionMeasure Measure(string name, Action<int> prepare, Action act, Action<int> check) =>
            new() { Project = screen.Project.Name, Name = name, Prepare = prepare, Act = _ => act(), Check = check };

        public void Run()
        {
            screen.OpenEveryEntry();
            var moves = Math.Min(MovesDown, layers.Count - 1);
            var layer = layers[0];
            screen.Tree.Inspector.Inspect(screen.NodeOf(composition));
            new MeasuredTreeAdd(screen).Select(layer);
            screen.UndoManager.Clear();

            run([Measure("Move a layer down one place",
                number =>
                {
                    if (number % moves == 0)
                    {
                        screen.UndoEverything();
                        AssertIsBack();
                        new MeasuredTreeAdd(screen).Select(layer);
                    }

                    screen.Settle();
                },
                () => screen.Run(screen.Tree.ItemCommands.MoveItemDownByKeyCommand),
                number => AssertIsAt(layer, number % moves + 1))]);

            while (stack.ManagerData.Items.IndexOf(layer) < moves)
                screen.Run(screen.Tree.ItemCommands.MoveItemDownByKeyCommand);
            screen.UndoManager.Clear();

            run([Measure("Move a layer to the top",
                _ =>
                {
                    screen.UndoEverything();
                    AssertIsAt(layer, moves);
                    new MeasuredTreeAdd(screen).Select(layer);
                },
                () => screen.Run(screen.Tree.ItemCommands.MoveItemToTopByKeyCommand),
                _ => AssertIsBack())]);
        }

        // The other layers keep their order.
        private void AssertIsAt(IControl layer, int index)
        {
            Assert.Equal(index, stack.ManagerData.Items.IndexOf(layer));
            Assert.Equal(layers.Where(other => !ReferenceEquals(other, layer)), stack.ManagerData.Items.Where(other => !ReferenceEquals(other, layer)));
            Assert.Same(screen.NodeOf(layer), screen.Tree.Selection.SelectedNode);
            screen.AssertShowsTheProject();
        }

        private void AssertIsBack()
        {
            Assert.Equal(layers, stack.ManagerData.Items);
            screen.AssertShowsTheProject();
        }
    }
}
