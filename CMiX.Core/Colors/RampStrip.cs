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
            var colors = stops.Select(stop => Parse(stop.Color)).ToArray();
            var bytes = new byte[width * 4];
            for (var i = 0; i < width; i++)
            {
                var position = 0f;
                if (width > 1)
                    position = i / (float)(width - 1);

                WriteColorAt(stops, colors, position, bytes.AsSpan(i * 4, 4));
            }

            return bytes;
        }

        private static void WriteColorAt(IReadOnlyList<RampStop> stops, byte[][] colors, float position, Span<byte> texel)
        {
            if (position <= stops[0].Position)
            {
                colors[0].CopyTo(texel);
                return;
            }

            if (position >= stops[stops.Count - 1].Position)
            {
                colors[stops.Count - 1].CopyTo(texel);
                return;
            }

            var next = 1;
            while (stops[next].Position < position)
                next++;

            var start = stops[next - 1].Position;
            var span = stops[next].Position - start;
            var t = 1f;
            if (span > 0)
                t = (position - start) / span;

            WriteLerp(colors[next - 1], colors[next], t, texel);
        }

        private static void WriteLerp(byte[] a, byte[] b, float t, Span<byte> texel)
        {
            for (var c = 0; c < 4; c++)
                texel[c] = (byte)Math.Round(a[c] + (b[c] - a[c]) * t, MidpointRounding.AwayFromZero);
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
