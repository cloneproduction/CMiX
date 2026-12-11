// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Colors;
using Xunit;

namespace CMiX.Core.Tests.Colors
{
    // The strip of a ramp: the texels between the stops, outside them and their byte order.
    public class RampStripTests
    {
        private static Ramp RampOf(params RampStop[] stops) => new(stops);

        private static byte[] Texel(IReadOnlyList<byte> bytes, int index) =>
            new[] { bytes[index * 4], bytes[index * 4 + 1], bytes[index * 4 + 2], bytes[index * 4 + 3] };

        [Fact]
        public void Bytes_OfAWidth_HasFourBytesPerTexel()
        {
            var bytes = RampStrip.Bytes(Ramp.Default(), 256);

            Assert.Equal(1024, bytes.Count);
        }

        [Fact]
        public void Bytes_OfTheDefaultRamp_StartsBlackAndEndsWhite()
        {
            var bytes = RampStrip.Bytes(Ramp.Default(), 256);

            Assert.Equal(new byte[] { 0, 0, 0, 255 }, Texel(bytes, 0));
            Assert.Equal(new byte[] { 255, 255, 255, 255 }, Texel(bytes, 255));
        }

        [Fact]
        public void Bytes_BetweenTwoStops_LerpsInEncodedValues()
        {
            var bytes = RampStrip.Bytes(Ramp.Default(), 3);

            Assert.Equal(new byte[] { 128, 128, 128, 255 }, Texel(bytes, 1));
        }

        [Fact]
        public void Bytes_OfAStopInTheMiddle_GivesItsColorThere()
        {
            var ramp = RampOf(
                new RampStop(0f, "#FF000000"),
                new RampStop(0.5f, "#FFFF0000"),
                new RampStop(1f, "#FFFFFFFF"));

            var bytes = RampStrip.Bytes(ramp, 3);

            Assert.Equal(new byte[] { 255, 0, 0, 255 }, Texel(bytes, 1));
        }

        [Fact]
        public void Bytes_OutsideTheStops_GiveTheEdgeColors()
        {
            var ramp = RampOf(
                new RampStop(0.25f, "#FF0000FF"),
                new RampStop(0.75f, "#FF00FF00"));

            var bytes = RampStrip.Bytes(ramp, 5);

            Assert.Equal(new byte[] { 0, 0, 255, 255 }, Texel(bytes, 0));
            Assert.Equal(new byte[] { 0, 255, 0, 255 }, Texel(bytes, 4));
        }

        [Fact]
        public void Bytes_OfAnAlphaStop_PutsTheAlphaLast()
        {
            var ramp = RampOf(
                new RampStop(0f, "#00FFFFFF"),
                new RampStop(1f, "#FFFFFFFF"));

            var bytes = RampStrip.Bytes(ramp, 3);

            Assert.Equal(new byte[] { 255, 255, 255, 128 }, Texel(bytes, 1));
        }
    }
}
