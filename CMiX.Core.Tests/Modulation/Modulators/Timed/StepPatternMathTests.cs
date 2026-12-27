// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Modulation.Modulators;
using Xunit;

namespace CMiX.Core.Tests.Modulation.Modulators.Timed;

public class StepPatternMathTests
{
    private static int[] IndicesOf(int count, StepDirection direction, int cycles) =>
        Enumerable.Range(0, cycles).Select(cycle => StepPatternMath.IndexAt(count, direction, cycle)).ToArray();

    private static StepPattern PatternOfIndices(int length) =>
        new(Enumerable.Range(0, length).Select(index => (float)index).ToArray());

    [Fact]
    public void IndexAt_ForwardOverThreeLoops_CountsUpAndRestarts()
    {
        Assert.Equal([0, 1, 2, 3, 0, 1, 2, 3, 0, 1, 2, 3], IndicesOf(4, StepDirection.Forward, 12));
    }

    [Fact]
    public void IndexAt_BackwardOverThreeLoops_CountsDownAndRestarts()
    {
        Assert.Equal([3, 2, 1, 0, 3, 2, 1, 0, 3, 2, 1, 0], IndicesOf(4, StepDirection.Backward, 12));
    }

    [Fact]
    public void IndexAt_PingPongOverThreeLoops_GoesUpAndDownWithoutRepeatingTheEnds()
    {
        Assert.Equal([0, 1, 2, 3, 2, 1, 0, 1, 2, 3, 2, 1, 0, 1, 2, 3, 2, 1], IndicesOf(4, StepDirection.PingPong, 18));
    }

    [Fact]
    public void IndexAt_RandomOverThreeLoops_StaysInTheCountAndVisitsMoreThanOneStep()
    {
        var indices = IndicesOf(4, StepDirection.Random, 12);

        Assert.All(indices, index => Assert.InRange(index, 0, 3));
        Assert.True(indices.Distinct().Count() > 1);
    }

    [Fact]
    public void IndexAt_RandomTwiceForOneCycle_GivesTheSameStep()
    {
        for (var cycle = 0; cycle < 100; cycle++)
            Assert.Equal(StepPatternMath.IndexAt(16, StepDirection.Random, cycle), StepPatternMath.IndexAt(16, StepDirection.Random, cycle));
    }

    [Theory]
    [InlineData(StepDirection.Forward)]
    [InlineData(StepDirection.Backward)]
    [InlineData(StepDirection.PingPong)]
    [InlineData(StepDirection.Random)]
    public void IndexAt_CountTwo_GivesOnlyTheTwoSteps(StepDirection direction)
    {
        Assert.All(IndicesOf(2, direction, 6), index => Assert.InRange(index, 0, 1));
    }

    [Fact]
    public void IndexAt_CountTwoInPingPong_Alternates()
    {
        Assert.Equal([0, 1, 0, 1, 0, 1], IndicesOf(2, StepDirection.PingPong, 6));
    }

    [Fact]
    public void IndexAt_CountSixtyFour_ReachesTheLastStepAndRestarts()
    {
        Assert.Equal(63, StepPatternMath.IndexAt(64, StepDirection.Forward, 63));
        Assert.Equal(0, StepPatternMath.IndexAt(64, StepDirection.Forward, 64));
        Assert.Equal(0, StepPatternMath.IndexAt(64, StepDirection.Backward, 63));
        Assert.Equal(63, StepPatternMath.IndexAt(64, StepDirection.PingPong, 63));
        Assert.Equal(62, StepPatternMath.IndexAt(64, StepDirection.PingPong, 64));
        Assert.Equal(0, StepPatternMath.IndexAt(64, StepDirection.PingPong, 126));
        Assert.All(IndicesOf(64, StepDirection.Random, 192), index => Assert.InRange(index, 0, 63));
    }

    [Theory]
    [InlineData(StepDirection.Forward)]
    [InlineData(StepDirection.Backward)]
    [InlineData(StepDirection.PingPong)]
    [InlineData(StepDirection.Random)]
    public void IndexAt_CountZeroOrOne_GivesTheFirstStep(StepDirection direction)
    {
        Assert.All(IndicesOf(0, direction, 5), index => Assert.Equal(0, index));
        Assert.All(IndicesOf(1, direction, 5), index => Assert.Equal(0, index));
        Assert.All(IndicesOf(-3, direction, 5), index => Assert.Equal(0, index));
    }

    [Fact]
    public void IndexAt_CountSixtyFive_ClampsToSixtyFour()
    {
        Assert.Equal(0, StepPatternMath.IndexAt(65, StepDirection.Forward, 64));
        Assert.Equal(63, StepPatternMath.IndexAt(65, StepDirection.Backward, 0));
        Assert.Equal(IndicesOf(64, StepDirection.Random, 100), IndicesOf(65, StepDirection.Random, 100));
    }

    [Fact]
    public void IndexAt_NegativeCycle_WrapsAsTheLoopBeforeCycleZero()
    {
        Assert.Equal(3, StepPatternMath.IndexAt(4, StepDirection.Forward, -1));
        Assert.Equal(0, StepPatternMath.IndexAt(4, StepDirection.Backward, -1));
        Assert.Equal(1, StepPatternMath.IndexAt(4, StepDirection.PingPong, -1));
        Assert.InRange(StepPatternMath.IndexAt(4, StepDirection.Random, -1), 0, 3);
    }

    [Theory]
    [InlineData(StepDirection.Forward)]
    [InlineData(StepDirection.Backward)]
    [InlineData(StepDirection.PingPong)]
    [InlineData(StepDirection.Random)]
    public void IndexAt_AVeryLargeOrNegativeCycle_StaysInTheCount(StepDirection direction)
    {
        foreach (var cycle in new[] { int.MinValue, -2_000_000_001, -5, 2_000_000_001, int.MaxValue })
        {
            foreach (var count in new[] { 1, 2, 3, 16, 64 })
                Assert.InRange(StepPatternMath.IndexAt(count, direction, cycle), 0, count - 1);
        }
    }

    [Fact]
    public void ValueAt_FullPattern_GivesTheValueOfTheStep()
    {
        var pattern = PatternOfIndices(StepPattern.ValueCount);

        Assert.Equal(5f, StepPatternMath.ValueAt(pattern, 16, StepDirection.Forward, 21));
        Assert.Equal(10f, StepPatternMath.ValueAt(pattern, 16, StepDirection.Backward, 21));
        Assert.Equal(0f, StepPatternMath.ValueAt(pattern, 0, StepDirection.Forward, 7));
        Assert.Equal(0f, StepPatternMath.ValueAt(pattern, 65, StepDirection.Forward, 64));
    }

    [Theory]
    [InlineData(StepDirection.Forward)]
    [InlineData(StepDirection.Backward)]
    [InlineData(StepDirection.PingPong)]
    [InlineData(StepDirection.Random)]
    public void ValueAt_PatternShorterThanTheCount_ClampsTheCountToThePattern(StepDirection direction)
    {
        var pattern = PatternOfIndices(3);

        for (var cycle = 0; cycle < 20; cycle++)
            Assert.InRange(StepPatternMath.ValueAt(pattern, 16, direction, cycle), 0f, 2f);
        Assert.Equal(2f, StepPatternMath.ValueAt(pattern, 16, StepDirection.Forward, 5));
    }

    [Fact]
    public void ValueAt_EmptyOrMissingPattern_GivesZero()
    {
        Assert.Equal(0f, StepPatternMath.ValueAt(new StepPattern([]), 16, StepDirection.Forward, 3));
        Assert.Equal(0f, StepPatternMath.ValueAt(null!, 16, StepDirection.Forward, 3));
    }
}
