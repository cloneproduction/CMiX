// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Values
{
    // DragRun: the value at the press, the running value of the moves, the snap and the move along a track.
    public class DragRunTests
    {
        private const double Length = 100;

        private static DragRun BeginAt(double value)
        {
            var run = new DragRun();
            run.Begin(value);
            return run;
        }

        [Fact]
        public void Move_AfterBegin_AddsTheMoveToTheValueAtThePress()
        {
            var run = BeginAt(4);

            Assert.Equal(5, run.Move(1, 0, 10));
            Assert.Equal(7.5, run.Move(2.5, 0, 10));
        }

        [Fact]
        public void Move_PastTheMaximumAndBack_KeepsTheRunningValueInTheRange()
        {
            var run = BeginAt(8);

            Assert.Equal(10, run.Move(5, 0, 10));
            Assert.Equal(7, run.Move(-3, 0, 10));
            Assert.Equal(0, run.Move(-20, 0, 10));
        }

        [Fact]
        public void Snap_TheRunningValue_GivesTheNearestStepInTheRange()
        {
            var run = BeginAt(4);
            run.Move(0.3, 0, 10);

            Assert.Equal(4.5, run.Snap(0.5, 0, 10));
            Assert.Equal(4.3, run.Move(0, 0, 10), 9);
            Assert.Equal(5, run.Snap(1, 5, 10));
        }

        [Fact]
        public void Restore_AfterMoves_GivesTheValueAtThePress()
        {
            var run = BeginAt(4);
            run.Move(3, 0, 10);
            run.MoveAlong(20, Length, 0, 10, KeyModifiers.None);

            Assert.Equal(4, run.Restore());
        }

        [Fact]
        public void MoveAlong_NoKey_MovesTheRangeTimesThePartOfTheLength()
        {
            var run = BeginAt(4);

            Assert.Equal(5, run.MoveAlong(10, Length, 0, 10, KeyModifiers.None), 9);
            Assert.Equal(-15, BeginAt(-20).MoveAlong(10, Length, -50, 0, KeyModifiers.None), 9);
        }

        [Fact]
        public void MoveAlong_Shift_MovesATenth()
        {
            var run = BeginAt(4);

            Assert.Equal(4.1, run.MoveAlong(10, Length, 0, 10, KeyModifiers.Shift), 9);
        }

        [Fact]
        public void MoveAlong_Ctrl_SnapsToATenthOfTheRangeAndKeepsTheRunningValue()
        {
            var run = BeginAt(4);

            Assert.Equal(4, run.MoveAlong(3, Length, 0, 10, KeyModifiers.Control), 9);
            Assert.Equal(5, run.MoveAlong(3, Length, 0, 10, KeyModifiers.Control), 9);
            Assert.Equal(4.7, run.MoveAlong(1, Length, 0, 10, KeyModifiers.None), 9);
        }

        [Fact]
        public void MoveAlong_PastTheEnds_ClampsToTheMinimumAndTheMaximum()
        {
            var run = BeginAt(4);

            Assert.Equal(10, run.MoveAlong(1000, Length, 0, 10, KeyModifiers.None));
            Assert.Equal(0, run.MoveAlong(-2000, Length, 0, 10, KeyModifiers.None));
            Assert.Equal(10, run.MoveAlong(1000, Length, 0, 10, KeyModifiers.Control));
        }
    }
}
