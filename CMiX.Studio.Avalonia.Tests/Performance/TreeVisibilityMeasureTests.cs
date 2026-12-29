// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Engine;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures hide and solo in the tree, in the main window: a click on the eye and on the S of a layer, Show All, Clear Solo, and each move of
// a drag over the eyes. A solo is no undo step, so a second click takes it back. Every layer is closed. The inspector shows a composition.
// A measured part holds the input and the layout that it causes, and no drawing of a frame.
public class TreeVisibilityMeasureTests
{
    private const int WarmUpTurns = 3;

    // The small and the medium project have fewer layers.
    private const int HiddenLayers = 100;
    private const int SoloedLayers = 20;
    private const int DraggedEyes = 20;

    [MeasureFact]
    public Task HideAndSolo_LayersOfTheTree_WritesTheTimes() => UiThread.Run(() =>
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
        private const string Eye = "visibilityToggle";
        private const string Solo = "soloToggle";

        // Two clicks at one point are a double click, so each click is beside the one before.
        private const double ClickStep = 6;

        private readonly VisibilityProcessor visibility = screen.Provider.GetRequiredService<VisibilityProcessor>();
        private readonly IReadOnlyList<Layer> layers = MeasuredScreen.LayersOf(screen.Compositions[0]);
        private int clicks;

        public void Run()
        {
            screen.Tree.Inspect(screen.NodeOf(screen.Compositions[0]));
            screen.CloseEveryLayer();
            new MeasuredTreeAdd(screen).Select(screen.Compositions[0]);
            MeasureClicks();
            MeasureShowAll();
            MeasureClearSolo();
            MeasureDragOverEyes();
        }

        private ActionMeasure Measure(string name, Action<int> prepare, Action act, Action<int> check) =>
            new() { Project = screen.Project.Name, Name = name, Prepare = prepare, Act = _ => act(), Check = check };

        private void MeasureClicks()
        {
            Layer clicked = null!;
            var point = default(Point);

            void Ready(string toggle)
            {
                screen.ScrollToTop(screen.NodeOf(clicked));
                Settle();
                clicks++;
                point = PointOn(clicked, toggle) + new Vector(clicks % 2 * ClickStep - ClickStep / 2, 0);
                screen.MoveTo(point);
            }

            void Click()
            {
                screen.Input.Click(point);
                TestServiceProviderFactory.Pump();
            }

            run(
            [
                Measure("Hide a layer with a click on its eye",
                    number =>
                    {
                        clicked = layers[number % 2];
                        screen.UndoManager.Clear();
                        Ready(Eye);
                    },
                    Click,
                    _ => AssertIsHidden([clicked])),
                Measure("Undo the hide of a layer", _ => Settle(), screen.Undo, _ => AssertIsHidden([])),
                Measure("Solo a layer with a click on its S", _ => Ready(Solo), Click, _ => AssertIsSoloed([clicked])),
                Measure("End the solo with a second click", _ => Ready(Solo), Click, _ => AssertIsSoloed([])),
            ]);
        }

        private void MeasureShowAll()
        {
            var hidden = screen.Compositions.SelectMany(MeasuredScreen.LayersOf).Take(HiddenLayers).ToList();
            foreach (var layer in hidden)
                layer.Hidden.Value = true;
            TestServiceProviderFactory.Pump();
            screen.UndoManager.Clear();

            run(
            [
                Measure($"Show All of {hidden.Count} hidden layers",
                    _ =>
                    {
                        AssertIsHidden(hidden);
                        Settle();
                    },
                    () => screen.Run(screen.Tree.ShowAllCommand),
                    _ => AssertIsHidden([])),
                Measure($"Undo Show All of {hidden.Count} hidden layers", _ => Settle(), screen.Undo, _ => AssertIsHidden(hidden)),
            ]);
            screen.Run(screen.Tree.ShowAllCommand);
        }

        private void MeasureClearSolo()
        {
            var soloed = layers.Take(SoloedLayers).ToList();
            run([Measure($"Clear Solo of {soloed.Count} layers",
                _ =>
                {
                    foreach (var layer in soloed)
                        layer.Solo.Value = true;
                    TestServiceProviderFactory.Pump();
                    AssertIsSoloed(soloed);
                    Settle();
                },
                () => screen.Run(screen.Tree.ClearSoloCommand),
                _ => AssertIsSoloed([]))]);
        }

        // The press is on the first eye and each move goes to the next one. After the last eye the drag ends, one undo shows the layers again and a new drag starts.
        private void MeasureDragOverEyes()
        {
            var dragged = layers.Take(DraggedEyes).ToList();
            var moves = dragged.Count - 1;
            var points = new List<Point>();
            var target = default(Point);
            var isDragging = false;

            void Start()
            {
                screen.UndoManager.Clear();
                screen.ScrollToTop(screen.NodeOf(dragged[0]));
                Settle();
                points = dragged.Select(layer => PointOn(layer, Eye)).ToList();
                screen.MoveTo(points[0]);
                screen.Input.Press(points[0]);
                TestServiceProviderFactory.Pump();
                isDragging = true;
                AssertIsHidden(dragged.Take(1));
            }

            void End()
            {
                if (!isDragging)
                    return;

                screen.Input.Release(points[^1]);
                TestServiceProviderFactory.Pump();
                isDragging = false;
                Assert.Equal(1, screen.UndoManager.StepCount);
                screen.Undo();
                AssertIsHidden([]);
            }

            run([Measure($"Move to the next of {dragged.Count} eyes in a drag",
                number =>
                {
                    if (number % moves == 0)
                    {
                        End();
                        Start();
                    }

                    target = points[number % moves + 1];
                    Settle();
                },
                () =>
                {
                    screen.Input.Drag(target);
                    TestServiceProviderFactory.Pump();
                },
                number => AssertIsHidden(dragged.Take(number % moves + 2)))]);
            End();
        }

        private void Settle()
        {
            screen.Settle();
            TestWindows.StopPendingTimers();
        }

        private ToggleButton ToggleOf(Layer layer, string name) =>
            screen.View.Entries.EntryOf(screen.NodeOf(layer))!.Toggles.GetVisualDescendants().OfType<ToggleButton>()
                .Single(toggle => toggle.Name == name && toggle.IsEffectivelyVisible);

        // The toggle is in view, so the point is on it.
        private Point PointOn(Layer layer, string toggle)
        {
            var point = screen.Window.CenterOf(ToggleOf(layer, toggle));
            Assert.True(new Rect(screen.View.Scroller.Bounds.Size).Contains(screen.Window.TranslatePoint(point, screen.View.Scroller)!.Value));
            return point;
        }

        // Only these layers are hidden: for the engine, in the tree and on the eyes in view.
        private void AssertIsHidden(IEnumerable<Layer> expected)
        {
            var hidden = expected.ToHashSet();
            foreach (var layer in screen.Compositions.SelectMany(MeasuredScreen.LayersOf))
                Assert.Equal(hidden.Contains(layer), visibility.IsHidden(layer.ID));
            AssertEntriesShow(node => node.IsHidden, Eye, hidden);
        }

        // Only these layers are soloed, and the solo mutes the other layers of the composition.
        private void AssertIsSoloed(IReadOnlyList<Layer> soloed)
        {
            foreach (var layer in layers)
                Assert.Equal(soloed.Count > 0 && !soloed.Contains(layer), visibility.IsMutedBySolo(layer.ID));
            AssertEntriesShow(node => ((Layer)node.Item!).Solo.Value, Solo, soloed.ToHashSet());
            Assert.Equal(soloed.Count > 0, screen.Tree.IsAnySolo);
        }

        private void AssertEntriesShow(Func<TreeNode, bool> isOn, string toggle, IReadOnlySet<Layer> expected)
        {
            foreach (var entry in screen.View.Entries.RealizedEntries)
            {
                if (entry.DataContext is not TreeNode { Item: Layer layer } node)
                    continue;

                Assert.Equal(expected.Contains(layer), isOn(node));
                Assert.Equal(expected.Contains(layer), ToggleOf(layer, toggle).IsChecked);
            }
        }
    }
}
