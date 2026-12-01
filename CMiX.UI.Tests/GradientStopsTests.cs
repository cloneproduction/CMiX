// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using CMiX.UI.Controls.Gradient;
using Xunit;

namespace CMiX.UI.Tests
{
    public class GradientStopsTests
    {
        private static float[] Positions(GradientStops gradient) => gradient.Stops.Select(s => s.Position).ToArray();

        [Fact]
        public void Default_NewGradient_HasBlackAndWhiteAndTheLastStopActive()
        {
            var gradient = GradientStops.Default();

            Assert.Equal(new[] { 0f, 1f }, Positions(gradient));
            Assert.Equal("#FF000000", gradient.Stops[0].Color);
            Assert.Equal("#FFFFFFFF", gradient.Stops[1].Color);
            Assert.Equal(1, gradient.ActiveIndex);
            Assert.Same(gradient.Stops[1], gradient.Active);
        }

        [Fact]
        public void Add_APosition_KeepsTheOrderAndTakesTheColorThere()
        {
            var gradient = GradientStops.Default();

            gradient.Add(0.25f);

            Assert.Equal(new[] { 0f, 0.25f, 1f }, Positions(gradient));
            Assert.Equal(1, gradient.ActiveIndex);
            Assert.Equal("#FF404040", gradient.Active.Color);
        }

        [Fact]
        public void AddBetween_TheLastStopActive_PutsTheStopHalfwayToTheStopBeforeAndMakesItActive()
        {
            var gradient = GradientStops.Default();
            gradient.Add(0.5f);
            gradient.Select(2);

            gradient.AddBetween();

            Assert.Equal(new[] { 0f, 0.5f, 0.75f, 1f }, Positions(gradient));
            Assert.Equal(2, gradient.ActiveIndex);
        }

        [Fact]
        public void AddBetween_TheFirstStopActive_PutsTheStopHalfwayToTheStopAfter()
        {
            var gradient = GradientStops.Default();
            gradient.Select(0);

            gradient.AddBetween();

            Assert.Equal(new[] { 0f, 0.5f, 1f }, Positions(gradient));
            Assert.Equal(1, gradient.ActiveIndex);
            Assert.Equal("#FF808080", gradient.Active.Color);
        }

        [Fact]
        public void Remove_TwoStops_KeepsTwoStops()
        {
            var gradient = GradientStops.Default();

            gradient.Remove();

            Assert.Equal(2, gradient.Stops.Count);
            Assert.Equal(1, gradient.ActiveIndex);
        }

        [Fact]
        public void Remove_TheLastStopActive_MovesTheActiveIndexToTheStopBefore()
        {
            var gradient = GradientStops.Default();
            gradient.Add(0.5f);
            gradient.Select(2);

            gradient.Remove();

            Assert.Equal(new[] { 0f, 0.5f }, Positions(gradient));
            Assert.Equal(1, gradient.ActiveIndex);
        }

        [Fact]
        public void Remove_TheFirstStopActive_KeepsTheActiveIndexAtZero()
        {
            var gradient = GradientStops.Default();
            gradient.Add(0.5f);
            gradient.Select(0);

            gradient.Remove();

            Assert.Equal(new[] { 0.5f, 1f }, Positions(gradient));
            Assert.Equal(0, gradient.ActiveIndex);
        }

        [Fact]
        public void Move_PastAnotherStop_KeepsTheOrderAndTheActiveIndexFollowsTheMovedStop()
        {
            var gradient = GradientStops.Default();
            gradient.Add(0.25f);
            var moved = gradient.Active;

            gradient.Move(1, 0.75f);
            gradient.Move(0, 0.9f);

            Assert.Equal(new[] { 0.75f, 0.9f, 1f }, Positions(gradient));
            Assert.Equal(0, gradient.ActiveIndex);
            Assert.Equal(moved.Color, gradient.Active.Color);
        }

        [Fact]
        public void Move_OutsideZeroAndOne_ClampsToZeroAndOne()
        {
            var gradient = GradientStops.Default();
            gradient.Add(0.5f);

            gradient.Move(1, -3f);
            Assert.Equal(0f, gradient.Active.Position);

            gradient.Move(gradient.ActiveIndex, 7f);
            Assert.Equal(1f, gradient.Active.Position);
        }

        [Fact]
        public void SetColor_AHex_ChangesTheActiveStopOnly()
        {
            var gradient = GradientStops.Default();

            gradient.SetColor("#80FF0000");

            Assert.Equal("#FF000000", gradient.Stops[0].Color);
            Assert.Equal("#80FF0000", gradient.Stops[1].Color);
        }

        [Fact]
        public void ColorAt_HalfwayBetweenBlackAndWhite_RoundsAwayFromZero()
        {
            var gradient = GradientStops.Default();

            Assert.Equal("#FF808080", gradient.ColorAt(0.5f));
        }

        [Fact]
        public void ColorAt_TwoColorsWithAlpha_InterpolatesTheAlphaToo()
        {
            var gradient = GradientStops.Default();
            gradient.Select(0);
            gradient.SetColor("#00000000");

            Assert.Equal("#80808080", gradient.ColorAt(0.5f));
        }

        [Fact]
        public void ColorAt_OutsideTheFirstAndTheLastStop_HoldsTheirColor()
        {
            var gradient = GradientStops.Default();
            gradient.Move(0, 0.2f);
            gradient.Move(1, 0.8f);

            Assert.Equal("#FF000000", gradient.ColorAt(0.1f));
            Assert.Equal("#FFFFFFFF", gradient.ColorAt(0.9f));
        }

        [Fact]
        public void Reset_AfterEdits_GivesTheDefault()
        {
            var gradient = GradientStops.Default();
            gradient.Add(0.3f);
            gradient.SetColor("#FF00FF00");
            gradient.Move(0, 0.1f);

            gradient.Reset();

            Assert.Equal(new[] { 0f, 1f }, Positions(gradient));
            Assert.Equal("#FF000000", gradient.Stops[0].Color);
            Assert.Equal("#FFFFFFFF", gradient.Stops[1].Color);
            Assert.Equal(1, gradient.ActiveIndex);
        }

        [Fact]
        public void Changed_EveryEdit_IsRaisedOnce()
        {
            var gradient = GradientStops.Default();
            var count = 0;
            gradient.Changed += (_, _) => count++;

            gradient.Add(0.5f);
            Assert.Equal(1, count);
            gradient.AddBetween();
            Assert.Equal(2, count);
            gradient.Move(1, 0.4f);
            Assert.Equal(3, count);
            gradient.SetColor("#FF112233");
            Assert.Equal(4, count);
            gradient.Select(0);
            Assert.Equal(5, count);
            gradient.Remove();
            Assert.Equal(6, count);
            gradient.Reset();
            Assert.Equal(7, count);
        }

        [Fact]
        public void Changed_AnEditThatChangesNothing_IsNotRaised()
        {
            var gradient = GradientStops.Default();
            var count = 0;
            gradient.Changed += (_, _) => count++;

            gradient.Remove();
            gradient.Select(1);
            gradient.Select(9);
            gradient.Move(1, 1f);
            gradient.Move(1, 4f);
            gradient.SetColor("#FFFFFFFF");
            gradient.SetColor("not a color");
            gradient.Reset();

            Assert.Equal(0, count);
        }
    }
}
