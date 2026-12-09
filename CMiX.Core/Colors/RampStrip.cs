// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;

namespace CMiX.Core.Colors
{
    // The texels of the strip that a shader reads for a ramp: one row of width texels, R G B A bytes each.
    // The stops lerp in encoded values, so the strip goes into an R8G8B8A8_UNorm_SRgb texture as it is.
    public static class RampStrip
    {
        public static IReadOnlyList<byte> Bytes(Ramp ramp, int width)
        {
            var stops = ramp.Stops;
            var bytes = new byte[width * 4];
            for (var i = 0; i < width; i++)
            {
                var position = 0f;
                if (width > 1)
                    position = i / (float)(width - 1);

                var color = ColorAt(stops, position);
                Array.Copy(color, 0, bytes, i * 4, 4);
            }

            return bytes;
        }

        private static byte[] ColorAt(IReadOnlyList<RampStop> stops, float position)
        {
            if (position <= stops[0].Position)
                return Parse(stops[0].Color);

            var last = stops[stops.Count - 1];
            if (position >= last.Position)
                return Parse(last.Color);

            var next = 1;
            while (stops[next].Position < position)
                next++;

            var a = stops[next - 1];
            var b = stops[next];
            var span = b.Position - a.Position;
            var t = 1f;
            if (span > 0)
                t = (position - a.Position) / span;

            return Lerp(Parse(a.Color), Parse(b.Color), t);
        }

        private static byte[] Lerp(byte[] a, byte[] b, float t)
        {
            var result = new byte[4];
            for (var c = 0; c < 4; c++)
                result[c] = (byte)Math.Round(a[c] + (b[c] - a[c]) * t, MidpointRounding.AwayFromZero);
            return result;
        }

        // The color is #AARRGGBB. The bytes are R G B A.
        private static byte[] Parse(string color)
        {
            var value = uint.Parse(color.AsSpan(1), NumberStyles.HexNumber);
            return new[]
            {
                (byte)(value >> 16),
                (byte)(value >> 8),
                (byte)value,
                (byte)(value >> 24),
            };
        }
    }
}
