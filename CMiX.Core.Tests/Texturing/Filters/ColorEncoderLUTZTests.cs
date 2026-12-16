// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Core.Texturing.Filters;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.Texturing.Filters
{
    public class ColorEncoderLUTZTests
    {
        private const string Identity2 =
            "LUT_3D_SIZE 2\n" +
            "0 0 0\n1 0 0\n0 1 0\n1 1 0\n" +
            "0 0 1\n1 0 1\n0 1 1\n1 1 1\n";

        private static ColorEncoderLUTZ Create() =>
            (ColorEncoderLUTZ)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(ColorEncoderLUTZ));

        // The file is read on a background task, so the test waits for the error.
        private static async Task WaitFor(Func<bool> condition)
        {
            var end = DateTime.UtcNow.AddSeconds(10);
            while (!condition() && DateTime.UtcNow < end)
                await Task.Delay(10);
        }

        [Fact]
        public void LutError_OfANewFilter_IsEmpty()
        {
            Assert.Equal(string.Empty, Create().LutError);
        }

        [Fact]
        public async Task LutError_AfterABadFileThenAGoodFile_GivesTheErrorThenNothing()
        {
            using var folder = TempFolder.Create("lut");
            var filter = Create();

            filter.LutFile.FilePath.Value = folder.File("bad.cube", "LUT_3D_SIZE 129\n");
            await WaitFor(() => filter.LutError.Length > 0);
            Assert.Contains("128", filter.LutError);

            filter.LutFile.FilePath.Value = folder.File("good.cube", Identity2);
            await WaitFor(() => filter.LutError.Length == 0);
            Assert.Equal(string.Empty, filter.LutError);
        }

        [Fact]
        public async Task LutError_AfterTheFileIsCleared_IsEmpty()
        {
            using var folder = TempFolder.Create("lut");
            var filter = Create();
            filter.LutFile.FilePath.Value = folder.File("bad.cube", "LUT_1D_SIZE 2\n");
            await WaitFor(() => filter.LutError.Length > 0);

            filter.LutFile.FilePath.Value = string.Empty;

            Assert.Equal(string.Empty, filter.LutError);
        }

        [Fact]
        public async Task Lut_AfterAGoodFile_HoldsItsSizeAndItsColors()
        {
            using var folder = TempFolder.Create("lut");
            var filter = Create();

            filter.LutFile.FilePath.Value = folder.File("good.cube", Identity2);
            await WaitFor(() => filter.Lut.Size > 0);

            Assert.Equal(2, filter.Lut.Size);
            Assert.Equal(2 * 2 * 2 * 4, filter.Lut.Colors.Count);
        }
    }
}
