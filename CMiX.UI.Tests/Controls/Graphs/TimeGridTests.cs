// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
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

        [Theory]
        [InlineData(16, 4)]
        [InlineData(64, 16)]
        public void Steps_AMultipleOfFour_GiveABandOfFourSteps(int count, int bands)
        {
            var grid = TimeGrid.Steps(count);

            Assert.Equal(4, grid.UnitsPerBand);
            Assert.Equal(count, grid.Columns);
            Assert.Equal(bands, GraphBands.Bands(grid, new Rect(0, 0, 160, 40)).Count);
        }

        [Fact]
        public void Steps_NotAMultipleOfFour_EndWithAPartOfABand()
        {
            var bands = GraphBands.Bands(TimeGrid.Steps(6), new Rect(0, 0, 60, 40));

            Assert.Equal(2, bands.Count);
            Assert.Equal(40, bands[0].Width, 3);
            Assert.Equal(20, bands[1].Width, 3);
        }

        [Fact]
        public void Columns_NoLength_IsOne()
        {
            Assert.Equal(1, TimeGrid.Seconds(0).Columns);
            Assert.Equal(1, TimeGrid.Seconds(double.NaN).Columns);
            Assert.Equal(16, TimeGrid.Beats(4).Columns);
        }
    }
}
