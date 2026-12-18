// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Input;
using CMiX.UI.Drag;
using Xunit;

namespace CMiX.UI.Tests.Drag
{
    // DragStepRules: Shift makes a drag fine, and Ctrl snaps the value to a step.
    public class DragStepRulesTests
    {
        [Theory]
        [InlineData(KeyModifiers.None, 1.0)]
        [InlineData(KeyModifiers.Alt, 1.0)]
        [InlineData(KeyModifiers.Control, 1.0)]
        [InlineData(KeyModifiers.Shift, DragStepRules.FineFactor)]
        [InlineData(KeyModifiers.Shift | KeyModifiers.Control, DragStepRules.FineFactor)]
        public void FineFactorOf_TheKeys_GivesTheFactorOfTheMove(KeyModifiers modifiers, double expected)
        {
            Assert.Equal(expected, DragStepRules.FineFactorOf(modifiers));
        }

        [Fact]
        public void Constants_FineAndSnapSteps_AreATenthOneAndTen()
        {
            Assert.Equal(0.1, DragStepRules.FineFactor);
            Assert.Equal(1, DragStepRules.SnapStepDecimal);
            Assert.Equal(10, DragStepRules.SnapStepInteger);
        }

        [Theory]
        [InlineData(3.19, 1, 3)]
        [InlineData(3.6, 1, 4)]
        [InlineData(-3.19, 1, -3)]
        [InlineData(-3.6, 1, -4)]
        [InlineData(14, 10, 10)]
        [InlineData(16, 10, 20)]
        [InlineData(-16, 10, -20)]
        [InlineData(0.34, 0.1, 0.3)]
        [InlineData(-0.36, 0.1, -0.4)]
        public void Snap_AValue_GoesToTheNearestMultipleOfTheStep(double value, double step, double expected)
        {
            Assert.Equal(expected, DragStepRules.Snap(value, step), 9);
        }

        // Math.Round rounds a value halfway to the even multiple (MidpointRounding.ToEven, the .NET default).
        [Theory]
        [InlineData(2.5, 1, 2)]
        [InlineData(3.5, 1, 4)]
        [InlineData(-2.5, 1, -2)]
        [InlineData(15, 10, 20)]
        [InlineData(25, 10, 20)]
        public void Snap_AValueHalfway_GoesToTheEvenMultiple(double value, double step, double expected)
        {
            Assert.Equal(expected, DragStepRules.Snap(value, step), 9);
        }

        [Theory]
        [InlineData(50, 10, 50, 10)]
        [InlineData(-20, 10, 3, 10)]
        [InlineData(200, 10, 96, 10)]
        [InlineData(50, -5, 50, 3)]
        [InlineData(50, 40, 50, 16)]
        public void InsideTheTrack_APoint_StaysTheInsetInsideTheTrack(double x, double y, double expectedX, double expectedY)
        {
            var point = DragStepRules.InsideTheTrack(new Point(x, y), new Rect(0, 0, 100, 20));

            Assert.Equal(new Point(expectedX, expectedY), point);
        }

        [Fact]
        public void InsideTheTrack_ATrackShorterThanTwiceTheInset_KeepsItsMiddle()
        {
            var point = DragStepRules.InsideTheTrack(new Point(0, 0), new Rect(10, 10, 100, 4));

            Assert.Equal(new Point(13, 11.5), point);
        }
    }
}
