// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.UI.Controls.Graphs;
using Xunit;

namespace CMiX.UI.Tests.Controls.Graphs
{
    // The bands of a grid split the box from the left, one band for each band step of the grid.
    public class GraphBandsTests
    {
        private static readonly Rect Box = new(10, 20, 400, 100);

        [Fact]
        public void Bands_EightSeconds_GiveOneBandPerSecondOverTheBox()
        {
            var bands = GraphBands.Bands(TimeGrid.Seconds(8), Box);

            Assert.Equal(8, bands.Count);
            Assert.Equal(Box.Left, bands[0].Left, 3);
            Assert.Equal(Box.Left + Box.Width * 3 / 8, bands[3].Left, 3);
            Assert.Equal(Box.Right, bands[^1].Right, 3);
            Assert.All(bands, band => Assert.Equal(Box.Top, band.Top, 3));
            Assert.All(bands, band => Assert.Equal(Box.Height, band.Height, 3));
        }

        [Fact]
        public void Bands_NotAWholeNumber_EndWithAPartOfABand()
        {
            var bands = GraphBands.Bands(TimeGrid.Seconds(2.5), Box);

            Assert.Equal(3, bands.Count);
            Assert.Equal(Box.Width * 0.2, bands[2].Width, 3);
            Assert.Equal(Box.Right, bands[2].Right, 3);
        }

        [Fact]
        public void Bands_NoLength_AreEmpty() =>
            Assert.Empty(GraphBands.Bands(TimeGrid.Seconds(0), Box));

        [Fact]
        public void Bands_ThirtyTwoBeats_GiveOneBandPerBar() =>
            Assert.Equal(8, GraphBands.Bands(TimeGrid.Beats(32), Box).Count);

        [Fact]
        public void Bands_SixteenSteps_GiveFourBandsOfFourSteps()
        {
            var bands = GraphBands.Bands(TimeGrid.Steps(16), Box);

            Assert.Equal(4, bands.Count);
            Assert.All(bands, band => Assert.Equal(Box.Width / 4, band.Width, 3));
            Assert.Equal(Box.Left + Box.Width / 2, bands[2].Left, 3);
            Assert.Equal(Box.Right, bands[^1].Right, 3);
        }

        [Theory]
        [InlineData(0, "0")]
        [InlineData(7, "7")]
        public void Label_EightSeconds_IsTheStartSecondOfTheBand(int index, string text) =>
            Assert.Equal(text, GraphBands.Label(TimeGrid.Seconds(8), index));

        [Theory]
        [InlineData(1, "4")]
        [InlineData(7, "28")]
        public void Label_ThirtyTwoBeats_IsTheStartBeatOfTheBar(int index, string text) =>
            Assert.Equal(text, GraphBands.Label(TimeGrid.Beats(32), index));
    }
}
