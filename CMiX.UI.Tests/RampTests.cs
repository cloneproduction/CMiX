// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using CMiX.UI.Controls.ColorRamp;
using Xunit;

namespace CMiX.UI.Tests
{
    public class RampTests
    {
        private static float[] Positions(Ramp gradient) => gradient.Stops.Select(s => s.Position).ToArray();

        [Fact]
        public void Default_NewGradient_HasBlackAndWhiteAndTheLastStopActive()
        {
            var gradient = Ramp.Default();

            Assert.Equal(new[] { 0f, 1f }, Positions(gradient));
            Assert.Equal("#FF000000", gradient.Stops[0].Color);
            Assert.Equal("#FFFFFFFF", gradient.Stops[1].Color);
            Assert.Equal(1, gradient.ActiveIndex);
            Assert.Same(gradient.Stops[1], gradient.Active);
        }

        [Fact]
        public void Add_APosition_KeepsTheOrderAndTakesTheColorThere()
        {
            var gradient = Ramp.Default();

            gradient.Add(0.25f);

            Assert.Equal(new[] { 0f, 0.25f, 1f }, Positions(gradient));
            Assert.Equal(1, gradient.ActiveIndex);
            Assert.Equal("#FF404040", gradient.Active.Color);
        }

        [Fact]
        public void AddBetween_TheFirstStopActive_PutsTheStopHalfwayToTheStopAfterAndMakesItActive()
        {
            var gradient = Ramp.Default();
            gradient.Add(0.5f);
            gradient.Select(0);

            gradient.AddBetween();

            Assert.Equal(new[] { 0f, 0.25f, 0.5f, 1f }, Positions(gradient));
            Assert.Equal(1, gradient.ActiveIndex);
        }

        [Fact]
        public void AddBetween_TheLastStopActive_PutsTheStopHalfwayToTheStopBefore()
        {
            var gradient = Ramp.Default();
            gradient.Select(1);

            gradient.AddBetween();

            Assert.Equal(new[] { 0f, 0.5f, 1f }, Positions(gradient));
            Assert.Equal(1, gradient.ActiveIndex);
            Assert.Equal("#FF808080", gradient.Active.Color);
        }

        [Fact]
        public void Remove_TwoStops_KeepsTwoStops()
        {
            var gradient = Ramp.Default();

            gradient.Remove();

            Assert.Equal(2, gradient.Stops.Count);
            Assert.Equal(1, gradient.ActiveIndex);
        }

        [Fact]
        public void Remove_TheLastStopActive_MovesTheActiveIndexToTheStopBefore()
        {
            var gradient = Ramp.Default();
            gradient.Add(0.5f);
            gradient.Select(2);

            gradient.Remove();

            Assert.Equal(new[] { 0f, 0.5f }, Positions(gradient));
            Assert.Equal(1, gradient.ActiveIndex);
        }

        [Fact]
        public void Remove_TheFirstStopActive_KeepsTheActiveIndexAtZero()
        {
            var gradient = Ramp.Default();
            gradient.Add(0.5f);
            gradient.Select(0);

            gradient.Remove();

            Assert.Equal(new[] { 0.5f, 1f }, Positions(gradient));
            Assert.Equal(0, gradient.ActiveIndex);
        }

        [Fact]
        public void Move_PastAnotherStop_KeepsTheOrderAndTheActiveIndexFollowsTheMovedStop()
        {
            var gradient = Ramp.Default();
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
            var gradient = Ramp.Default();
            gradient.Add(0.5f);

            gradient.Move(1, -3f);
            Assert.Equal(0f, gradient.Active.Position);

            gradient.Move(gradient.ActiveIndex, 7f);
            Assert.Equal(1f, gradient.Active.Position);
        }

        [Fact]
        public void SetColor_AHex_ChangesTheActiveStopOnly()
        {
            var gradient = Ramp.Default();

            gradient.SetColor("#80FF0000");

            Assert.Equal("#FF000000", gradient.Stops[0].Color);
            Assert.Equal("#80FF0000", gradient.Stops[1].Color);
        }

        [Fact]
        public void ColorAt_HalfwayBetweenBlackAndWhite_RoundsAwayFromZero()
        {
            var gradient = Ramp.Default();

            Assert.Equal("#FF808080", gradient.ColorAt(0.5f));
        }

        [Fact]
        public void ColorAt_TwoColorsWithAlpha_InterpolatesTheAlphaToo()
        {
            var gradient = Ramp.Default();
            gradient.Select(0);
            gradient.SetColor("#00000000");

            Assert.Equal("#80808080", gradient.ColorAt(0.5f));
        }

        [Fact]
        public void ColorAt_OutsideTheFirstAndTheLastStop_HoldsTheirColor()
        {
            var gradient = Ramp.Default();
            gradient.Move(0, 0.2f);
            gradient.Move(1, 0.8f);

            Assert.Equal("#FF000000", gradient.ColorAt(0.1f));
            Assert.Equal("#FFFFFFFF", gradient.ColorAt(0.9f));
        }

        [Fact]
        public void Reset_AfterEdits_GivesTheDefault()
        {
            var gradient = Ramp.Default();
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
            var gradient = Ramp.Default();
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
            var gradient = Ramp.Default();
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

        [Fact]
        public void Load_ThreeStops_ReplacesTheStopsInOneChange()
        {
            var gradient = Ramp.Default();
            var count = 0;
            gradient.Changed += (_, _) => count++;

            gradient.Load(new[] { new RampStop(0f, "#FF000000"), new RampStop(0.5f, "#FFFF0000"), new RampStop(1f, "#FFFFFFFF") });

            Assert.Equal(new[] { 0f, 0.5f, 1f }, Positions(gradient));
            Assert.Equal("#FFFF0000", gradient.Stops[1].Color);
            Assert.Equal(1, count);
        }

        [Fact]
        public void Load_FewerStopsThanTheActiveIndex_KeepsTheActiveIndexInRange()
        {
            var gradient = Ramp.Default();
            gradient.Add(0.5f);
            gradient.Select(2);

            gradient.Load(new[] { new RampStop(0f, "#FF000000"), new RampStop(1f, "#FFFFFFFF") });

            Assert.Equal(1, gradient.ActiveIndex);
        }

        [Fact]
        public void Load_TheSameStopsOrOneStop_ChangesNothing()
        {
            var gradient = Ramp.Default();
            var count = 0;
            gradient.Changed += (_, _) => count++;

            gradient.Load(new[] { new RampStop(0f, "#FF000000"), new RampStop(1f, "#FFFFFFFF") });
            gradient.Load(new[] { new RampStop(0f, "#FFFF0000") });

            Assert.Equal(0, count);
            Assert.Equal(new[] { 0f, 1f }, Positions(gradient));
        }
    }
}
