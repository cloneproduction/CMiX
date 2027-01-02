// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Xunit;
using CMiX.Core.Engine.Machine;

namespace CMiX.Core.Tests.Engine.Machine;

// Reads the real card of this machine.
public class NvidiaCardTests
{
    private static readonly string LibraryPath = Path.Combine(Environment.SystemDirectory, "nvml.dll");

    [SkippableFact]
    public void Read_OfThisMachine_GivesNumbersInTheirRange()
    {
        Skip.IfNot(File.Exists(LibraryPath), "No NVIDIA driver: " + LibraryPath + " is missing.");
        var card = new NvidiaCard();

        // The second round opens the driver again.
        for (var round = 1; round <= 2; round++)
        {
            try
            {
                var numbers = card.Read();

                Assert.InRange(numbers.GpuPercent, 0, 100);
                Assert.True(numbers.VramTotal > 0);
                Assert.InRange(numbers.VramUsed, 1, numbers.VramTotal);
                Assert.Equal(numbers.VramTotal, card.Read().VramTotal);
            }
            finally
            {
                card.Free();
            }
        }

        card.Free();
    }
}
