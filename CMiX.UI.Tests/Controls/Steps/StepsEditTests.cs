// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using CMiX.UI.Controls.Steps;
using Xunit;

namespace CMiX.UI.Tests.Controls.Steps
{
    public class StepsEditTests
    {
        private static int CountChanges(StepsEdit steps, System.Action action)
        {
            var changes = 0;
            steps.Changed += (_, _) => changes++;
            action();
            return changes;
        }

        [Fact]
        public void New_NoArguments_HoldsSixtyFourZerosAndSixteenStepsWithTheFirstActive()
        {
            var steps = new StepsEdit();

            Assert.Equal(StepsEdit.ValueCount, steps.Values.Count);
            Assert.All(steps.Values, value => Assert.Equal(0f, value));
            Assert.Equal(16, steps.Count);
            Assert.Equal(0, steps.ActiveIndex);
        }

        [Fact]
        public void SetValue_AShownStep_SetsItAndClampsToZeroToOne()
        {
            var steps = new StepsEdit();

            steps.SetValue(3, 0.25f);
            steps.SetValue(4, 2f);
            steps.SetValue(5, -1f);

            Assert.Equal(0.25f, steps.Values[3]);
            Assert.Equal(1f, steps.Values[4]);
            Assert.Equal(0f, steps.Values[5]);
        }

        [Fact]
        public void SetValue_AHiddenStepOrNaN_ChangesNothing()
        {
            var steps = new StepsEdit();

            var changes = CountChanges(steps, () =>
            {
                steps.SetValue(16, 0.5f);
                steps.SetValue(-1, 0.5f);
                steps.SetValue(2, float.NaN);
            });

            Assert.Equal(0, changes);
            Assert.All(steps.Values, value => Assert.Equal(0f, value));
        }

        [Fact]
        public void SetValuesBetween_LeftToRight_SetsEveryStepBetween()
        {
            var steps = new StepsEdit();

            steps.SetValuesBetween(2, 6, 0.75f);

            Assert.Equal(new[] { 0f, 0f, 0.75f, 0.75f, 0.75f, 0.75f, 0.75f, 0f }, steps.Values.Take(8).ToArray());
        }

        [Fact]
        public void SetValuesBetween_RightToLeftOverSkippedSteps_SetsEveryStepBetween()
        {
            var steps = new StepsEdit();
            steps.SetValuesBetween(1, 1, 0.5f);

            steps.SetValuesBetween(9, 1, 0.5f);

            Assert.Equal(0f, steps.Values[0]);
            Assert.All(steps.Values.Skip(1).Take(9), value => Assert.Equal(0.5f, value));
            Assert.Equal(0f, steps.Values[10]);
        }

        [Fact]
        public void SetValuesBetween_PastTheCount_StopsAtTheLastShownStep()
        {
            var steps = new StepsEdit();
            steps.SetCount(4);

            steps.SetValuesBetween(2, 40, 2f);

            Assert.Equal(new[] { 0f, 0f, 1f, 1f, 0f }, steps.Values.Take(5).ToArray());
        }

        [Fact]
        public void SetCount_SmallerThenLarger_KeepsTheValuesAfterTheCount()
        {
            var steps = new StepsEdit();
            steps.SetValuesBetween(0, 15, 0.5f);

            steps.SetCount(4);
            steps.SetCount(16);

            Assert.Equal(16, steps.Count);
            Assert.All(steps.Values.Take(16), value => Assert.Equal(0.5f, value));
        }

        [Fact]
        public void SetCount_OutOfTheRange_ClampsAsTheCore()
        {
            var steps = new StepsEdit();

            steps.SetCount(0);
            Assert.Equal(StepsEdit.MinimumCount, steps.Count);

            steps.SetCount(65);
            Assert.Equal(StepsEdit.ValueCount, steps.Count);
        }

        [Fact]
        public void SetCount_BelowTheActiveStep_MakesTheLastShownStepActive()
        {
            var steps = new StepsEdit();
            steps.Select(12);

            steps.SetCount(8);
            Assert.Equal(7, steps.ActiveIndex);

            steps.SetCount(16);
            Assert.Equal(7, steps.ActiveIndex);
        }

        [Fact]
        public void Select_AShownStep_MakesItActiveAndIgnoresAHiddenStep()
        {
            var steps = new StepsEdit();

            steps.Select(5);
            steps.Select(16);
            steps.Select(-1);

            Assert.Equal(5, steps.ActiveIndex);
        }

        [Fact]
        public void Load_ShortAndOutOfRangeValues_PadsWithZerosAndClamps()
        {
            var steps = new StepsEdit();

            steps.Load(new[] { 0.5f, 3f, -2f });

            Assert.Equal(new[] { 0.5f, 1f, 0f, 0f }, steps.Values.Take(4).ToArray());
            Assert.Equal(StepsEdit.ValueCount, steps.Values.Count);
        }

        [Fact]
        public void Changed_EachChange_FiresOnceAndNotForTheSameState()
        {
            var steps = new StepsEdit();

            Assert.Equal(1, CountChanges(steps, () => steps.SetValue(0, 0.5f)));
            Assert.Equal(1, CountChanges(steps, () => steps.SetValuesBetween(0, 10, 0.25f)));
            Assert.Equal(1, CountChanges(steps, () => steps.SetCount(8)));
            Assert.Equal(1, CountChanges(steps, () => steps.Select(3)));
            Assert.Equal(1, CountChanges(steps, () => steps.Load(new[] { 1f })));

            Assert.Equal(0, CountChanges(steps, () =>
            {
                steps.SetValue(0, 1f);
                steps.SetValuesBetween(1, 7, 0f);
                steps.SetCount(8);
                steps.Select(3);
                steps.Load(new[] { 1f });
            }));
        }

        [Fact]
        public void PlayheadIndexAt_TheMiddleOfAStep_GivesThatStep()
        {
            var steps = new StepsEdit();
            steps.SetCount(4);

            Assert.Equal(0, steps.PlayheadIndexAt(0.125));
            Assert.Equal(2, steps.PlayheadIndexAt((2 + 0.5) / 4));
            Assert.Equal(3, steps.PlayheadIndexAt(0.875));
        }

        [Fact]
        public void PlayheadIndexAt_NaNOrOutOfTheRange_GivesMinusOne()
        {
            var steps = new StepsEdit();

            Assert.Equal(-1, steps.PlayheadIndexAt(double.NaN));
            Assert.Equal(-1, steps.PlayheadIndexAt(-0.1));
            Assert.Equal(-1, steps.PlayheadIndexAt(1));
        }
    }
}
