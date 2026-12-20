// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;

namespace CMiX.Hap.Tests.Support;

// Waits for a condition of another thread with short polls, and fails after a few seconds.
internal static class Polling
{
    private const int TimeoutMilliseconds = 5000;

    public static void Until(Func<bool> condition, string what)
    {
        var watch = Stopwatch.StartNew();
        while (!condition())
        {
            if (watch.ElapsedMilliseconds > TimeoutMilliseconds)
                Assert.Fail($"The wait timed out: {what}.");
            Thread.Sleep(1);
        }
    }
}
