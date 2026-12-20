// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Audio;

// Reads the clip audio at a fractional frame position: a Catmull-Rom curve through four frames, per channel.
// At the fraction 0 the result is the sample of the frame, bit for bit.
internal static class CubicResampler
{
    // The value between at and after. Fraction goes from 0 (at) to 1 (after).
    public static float Interpolate(float before, float at, float after, float afterNext, float fraction)
    {
        var slope = after - before;
        var curve = 2 * before - 5 * at + 4 * after - afterNext;
        var cubic = 3 * (at - after) + afterNext - before;
        return at + 0.5f * fraction * (slope + fraction * (curve + fraction * cubic));
    }

    // Writes the interleaved channels at the position into output. The four frames come in clip order.
    public static void Interpolate(
        ReadOnlySpan<float> before, ReadOnlySpan<float> at, ReadOnlySpan<float> after, ReadOnlySpan<float> afterNext,
        float fraction, Span<float> output)
    {
        for (var channel = 0; channel < output.Length; channel++)
            output[channel] = Interpolate(before[channel], at[channel], after[channel], afterNext[channel], fraction);
    }
}
