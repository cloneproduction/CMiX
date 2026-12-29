// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Areas;
using CMiX.UI.Areas.Tree;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures the areas of the main window, with every entry of the tree open and 50 filters in the inspector: a drag of the edge between the
// tree and the inspector, with one time for each move, then the maximize of an area and its restore.
// The measured part holds the input and the layout, and no drawing of a frame.
public class AreaMeasureTests
{
    private const int WarmUpTurns = 3;

    [MeasureFact]
    public Task Resize_TheAreas_WritesTheTimes() => UiThread.Run(() =>
    {
        RunOn(MeasuredProject.Small, move => ActionMeasure.WarmUp([move], Measures.Moves), actions => ActionMeasure.WarmUp(actions, WarmUpTurns));
        RunOn(MeasuredProject.Medium, move => move.RunWithNoWarmUp(Measures.Moves), actions => ActionMeasure.RunInTurn(actions));
        RunOn(MeasuredProject.Large, move => move.RunWithNoWarmUp(Measures.Moves), actions => ActionMeasure.RunInTurn(actions));
    });

    private static void RunOn(MeasuredProject project, Action<ActionMeasure> runMoves, Action<IReadOnlyList<ActionMeasure>> runTurns)
    {
        using var screen = MeasuredScreen.Show(project);
        var measures = new Measures(screen);
        runMoves(measures.Move());
        measures.EndTheMoves();
        runTurns(measures.MaximizeTheInspector());
        runTurns(measures.MaximizeTheTree());
    }

    private sealed class Measures
    {
        // The way to the left and back to the start.
        public const int Moves = 100;

        private const int Filters = 50;
        private const double PixelsPerMove = 4;

        // The layout rounds the edge to a whole pixel.
        private const double Tolerance = 1;

        private readonly MeasuredScreen screen;
        private readonly MeasuredInspector inspector;
        private readonly PanelAreas areas;
        private readonly AreaSplit split;
        private readonly AreaLeaf treeArea;
        private readonly AreaLeaf inspectorArea;
        private readonly Border treeHost;
        private readonly Border inspectorHost;
        private readonly Rect treeAtStart;
        private readonly Rect inspectorAtStart;
        private Point press;
        private Point pointer;

        public Measures(MeasuredScreen screen)
        {
            this.screen = screen;
            inspector = new MeasuredInspector(screen);
            areas = screen.Window.FindControl<PanelAreas>("panelAreas")!;
            treeArea = AreaOf(screen.View);
            inspectorArea = AreaOf(screen.Inspector);
            split = areas.Tree!.Edges().Single(edge => edge.First == treeArea && edge.Second == inspectorArea);
            treeHost = areas.HostOf(treeArea)!;
            inspectorHost = areas.HostOf(inspectorArea)!;

            var layer = (Layer)MeasuredKinds.Add(screen.Compositions[0].LayerManager, typeof(Layer));
            for (var i = 0; i < Filters; i++)
                MeasuredKinds.Add(layer.TextureModifierManager, typeof(Blur));
            screen.OpenEveryEntry();
            inspector.Show(layer);
            treeAtStart = treeHost.Bounds;
            inspectorAtStart = inspectorHost.Bounds;
        }

        public ActionMeasure Move() => new()
        {
            Project = screen.Project.Name,
            Name = $"Drag the edge between the tree and the inspector, one move, filters shown: {Filters}",
            Prepare = number =>
            {
                if (number == 0)
                    PressTheEdge();
                pointer = press + new Vector(OffsetAfter(number + 1), 0);
                inspector.Settle();
            },
            Act = _ =>
            {
                screen.Input.Drag(pointer);
                TestServiceProviderFactory.Pump();
            },
            Check = number => AssertEdgeIsAt(OffsetAfter(number + 1)),
        };

        public void EndTheMoves()
        {
            screen.Input.Release(pointer);
            TestServiceProviderFactory.Pump();
            AssertEdgeIsAt(0);
        }

        public IReadOnlyList<ActionMeasure> MaximizeTheInspector() => MaximizeAndRestore("inspector", inspectorArea, inspectorHost, screen.Inspector);

        public IReadOnlyList<ActionMeasure> MaximizeTheTree() => MaximizeAndRestore("tree", treeArea, treeHost, screen.View);

        private AreaLeaf AreaOf(Visual view) => areas.Tree!.Leaves().Single(leaf => areas.HostOf(leaf)!.IsVisualAncestorOf(view));

        private void PressTheEdge()
        {
            press = screen.PointOn(areas.EdgeOf(split)!);
            screen.MoveTo(press);
            screen.Input.Press(press);
            pointer = press;
        }

        private static double OffsetAfter(int moves) => -PixelsPerMove * Math.Min(moves, Moves - moves);

        // The tree and the inspector share the width, and each view fills its area.
        private void AssertEdgeIsAt(double offset)
        {
            Assert.Equal(treeAtStart.Width + offset, treeHost.Bounds.Width, Tolerance);
            Assert.Equal(inspectorAtStart.X + offset, inspectorHost.Bounds.X, Tolerance);
            Assert.Equal(inspectorAtStart.Right, inspectorHost.Bounds.Right, Tolerance);
            Assert.Equal(treeHost.Bounds.Width, treeHost.Child!.Bounds.Width);
            Assert.Equal(inspectorHost.Bounds.Width, inspectorHost.Child!.Bounds.Width);
        }

        private IReadOnlyList<ActionMeasure> MaximizeAndRestore(string name, AreaLeaf area, Border host, Control view)
        {
            var before = host.Bounds;
            var viewBefore = view.Bounds.Size;
            return
            [
                Measure($"Maximize the {name}",
                    () =>
                    {
                        // The restore before it has no drawing yet, and the pointer needs one.
                        inspector.Settle();
                        screen.MoveTo(screen.PointOn(host));
                        inspector.Settle();
                        Assert.Same(area, areas.AreaUnderPointer);
                    },
                    () =>
                    {
                        Assert.Same(area, areas.Tree!.Maximized);
                        Assert.Equal(new Rect(areas.Bounds.Size), host.Bounds);
                        Assert.True(view.Bounds.Width > viewBefore.Width && view.Bounds.Height > viewBefore.Height);
                        Assert.All(areas.Tree.Leaves(), leaf => Assert.Equal(leaf == area, areas.HostOf(leaf)!.IsVisible));
                    }),
                Measure($"Restore the areas after the {name}", inspector.Settle,
                    () =>
                    {
                        Assert.Null(areas.Tree!.Maximized);
                        Assert.Equal(before, host.Bounds);
                        Assert.Equal(viewBefore, view.Bounds.Size);
                        Assert.All(areas.Tree.Leaves(), leaf => Assert.True(areas.HostOf(leaf)!.IsVisible));
                    }),
            ];
        }

        private ActionMeasure Measure(string name, Action prepare, Action check) => new()
        {
            Project = screen.Project.Name,
            Name = $"{name}, filters shown: {Filters}",
            Prepare = _ => prepare(),
            Act = _ => screen.Run(areas.ToggleMaximizeCommand),
            Check = _ => check(),
        };
    }
}
