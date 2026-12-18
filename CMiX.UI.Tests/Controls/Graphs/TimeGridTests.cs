// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Controls.Graphs;
using Xunit;

namespace CMiX.UI.Tests.Controls.Graphs
{
    // The grid of the Time axis picks the first band step that gives 16 bands at most.
    public class TimeGridTests
    {
        [Theory]
        [InlineData(16, 1)]
        [InlineData(17, 5)]
        [InlineData(60, 5)]
        [InlineData(100, 10)]
        public void UnitsPerBand_Seconds_IsTheFirstStepThatGivesSixteenBandsAtMost(double seconds, double unitsPerBand) =>
            Assert.Equal(unitsPerBand, TimeGrid.Seconds(seconds).UnitsPerBand);

        [Theory]
        [InlineData(16, 1)]
        [InlineData(32, 4)]
        [InlineData(128, 16)]
        public void UnitsPerBand_Beats_IsABeatABarOrFourBars(double beats, double unitsPerBand) =>
            Assert.Equal(unitsPerBand, TimeGrid.Beats(beats).UnitsPerBand);

        [Fact]
        public void UnitsPerBand_AboveTheLastStep_KeepsTheLastStep() =>
            Assert.Equal(10, TimeGrid.Seconds(1000).UnitsPerBand);

        [Fact]
        public void Columns_NoLength_IsOne()
        {
            Assert.Equal(1, TimeGrid.Seconds(0).Columns);
            Assert.Equal(1, TimeGrid.Seconds(double.NaN).Columns);
            Assert.Equal(16, TimeGrid.Beats(4).Columns);
        }
    }
}
