// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;

namespace CMiX.Hap.Tests.Support;

// Decodes a sample with TryDecode and with TryDecodeParallel, and checks that both give the same result.
// The output of TryDecodeParallel has guard bytes after the frame, and the guard bytes must stay.
internal static class HapDecoderComparison
{
    private const int Guard = 64;
    private const byte GuardValue = 0xEE;

    // Returns the error of TryDecodeParallel. A decoded frame must have the same bytes as the serial frame.
    public static HapDecodeError AssertSameResult(byte[] sample, HapFrameLayout layout)
    {
        var serial = GuardedOutput(layout);
        var parallel = GuardedOutput(layout);

        var serialDecoded = HapDecoder.TryDecode(sample, layout, serial, out var serialError);
        var parallelDecoded = HapDecoder.TryDecodeParallel(sample, layout, parallel, out var parallelError);

        Assert.Equal(serialDecoded, parallelDecoded);
        Assert.Equal(serialError, parallelError);
        Assert.Equal(parallelError == HapDecodeError.None, parallelDecoded);
        if (serialDecoded)
            Assert.Equal(serial, parallel);
        Assert.All(parallel[layout.TotalByteCount..], value => Assert.Equal(GuardValue, value));
        return parallelError;
    }

    private static byte[] GuardedOutput(HapFrameLayout layout) =>
        Enumerable.Repeat(GuardValue, layout.TotalByteCount + Guard).ToArray();
}
