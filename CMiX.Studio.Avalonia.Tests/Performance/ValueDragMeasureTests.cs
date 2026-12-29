// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures a drag in the editors of the inspector: on the color disc, of a point of a curve, of a stop of a ramp and of a bar of a step pattern.
// One drag has 100 moves with one time for each, then its release makes the undo step. The release is measured in short drags.
// The measured part holds the input and the layout, and no drawing of a frame.
public class ValueDragMeasureTests
{
    private const int WarmUpReleases = 5;
    private const int Releases = 30;

    [MeasureFact]
    public Task Drag_InTheEditors_WritesTheTimes() => UiThread.Run(() =>
    {
        // The end of a drag places the cursor. The real one stays where it is.
        using var cursor = new CursorSpy();
        RunOn(MeasuredProject.Small, WarmUpReleases, (action, calls) => ActionMeasure.WarmUp([action], calls));
        RunOn(MeasuredProject.Medium, Releases, (action, calls) => action.RunWithNoWarmUp(calls));
        RunOn(MeasuredProject.Large, Releases, (action, calls) => action.RunWithNoWarmUp(calls));
    });

    private static void RunOn(MeasuredProject project, int releases, Action<ActionMeasure, int> run)
    {
        using var screen = MeasuredScreen.Show(project);
        var inspector = new MeasuredInspector(screen);
        foreach (var drag in new MeasuredValueDrags(screen, inspector).All())
        {
            inspector.Show(drag.Item);
            var measures = new Measures(screen, inspector, drag);
            run(measures.Move(), MeasuredValueDrags.Moves);
            measures.EndTheMoves();
            run(measures.Release(), releases);
        }
    }

    private sealed class Measures(MeasuredScreen screen, MeasuredInspector inspector, MeasuredValueDrag drag)
    {
        // Longer than the time between two messages of a drag, so each move sends its value.
        private static readonly TimeSpan SendInterval = TimeSpan.FromMilliseconds(20);

        private Point start;
        private Point pointer;
        private object valueAtPress = null!;

        public ActionMeasure Move()
        {
            object before = null!;
            return Measure($"Drag {drag.Name}, one move",
                number =>
                {
                    if (number == 0)
                        PressAndStart();
                    before = drag.Value();
                    pointer = start + drag.Path(number + 1);
                    inspector.Settle();
                    Thread.Sleep(SendInterval);
                },
                () => screen.Input.Drag(pointer),
                () =>
                {
                    Assert.NotEqual(before, drag.Value());
                    AssertShowsTheValue(0);
                });
        }

        public void EndTheMoves()
        {
            screen.Input.Release(pointer);
            TestServiceProviderFactory.Pump();
            AssertIsOneUndoStep();
        }

        public ActionMeasure Release() =>
            Measure($"Release {drag.Name}", _ => PressAndStart(), () => screen.Input.Release(pointer), AssertIsOneUndoStep);

        private ActionMeasure Measure(string name, Action<int> prepare, Action act, Action check) => new()
        {
            Project = screen.Project.Name,
            Name = name,
            Prepare = prepare,
            Act = _ =>
            {
                act();
                TestServiceProviderFactory.Pump();
            },
            Check = _ => check(),
        };

        // The pointer holds the part at the start of the path, and the value moved a little.
        private void PressAndStart()
        {
            drag.TakeBack();
            screen.UndoManager.Clear();
            start = drag.Start();
            Assert.True(new Rect(screen.Window.Bounds.Size).Contains(start));
            valueAtPress = drag.Value();

            var press = start - MeasuredValueDrags.PressToStart;
            screen.MoveTo(press);
            screen.Input.Press(press);
            screen.Input.Drag(start);
            pointer = start;
            inspector.Settle();
            Assert.NotEqual(valueAtPress, drag.Value());
            AssertShowsTheValue(0);
        }

        private void AssertShowsTheValue(int undoSteps)
        {
            Assert.True(drag.Shows(), $"The editor does not show the value of {drag.Name}.");
            Assert.Equal(undoSteps, screen.UndoManager.StepCount);
        }

        // The undo gives the value of the press.
        private void AssertIsOneUndoStep()
        {
            Assert.NotEqual(valueAtPress, drag.Value());
            AssertShowsTheValue(1);
            screen.Undo();
            Assert.Equal(valueAtPress, drag.Value());
            AssertShowsTheValue(0);
        }
    }
}
