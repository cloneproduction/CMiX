// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using System.Text;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Luts;
using Xunit;

namespace CMiX.Core.Tests.Texturing.Luts
{
    public class CubeLutReaderTests
    {
        // The identity table of size 2: red changes first, then green, then blue.
        private const string Identity2 =
            "LUT_3D_SIZE 2\n" +
            "0 0 0\n1 0 0\n0 1 0\n1 1 0\n" +
            "0 0 1\n1 0 1\n0 1 1\n1 1 1\n";

        private static CubeLutFile ReadText(string text)
        {
            using var folder = TempFolder.Create("cube");
            return CubeLutReader.Read(folder.File("look.cube", text));
        }

        private static float[] TexelAt(CubeLutFile file, int x, int y)
        {
            var colors = file.Colors.ToArray();
            var index = (y * file.Size * file.Size + x) * 4;
            return new[] { colors[index], colors[index + 1], colors[index + 2], colors[index + 3] };
        }

        [Fact]
        public void Read_AnIdentityFileOfSize2_GivesTheIdentityStrip()
        {
            var file = ReadText(Identity2);

            Assert.Equal(string.Empty, file.Error);
            Assert.Equal(2, file.Size);
            Assert.Equal(4 * 2 * 4, file.Colors.Count);
            for (var blue = 0; blue < 2; blue++)
            for (var green = 0; green < 2; green++)
            for (var red = 0; red < 2; red++)
                Assert.Equal(new float[] { red, green, blue, 1 }, TexelAt(file, red + blue * 2, green));
        }

        [Fact]
        public void Read_OneLine_GoesToItsPlaceInTheStrip()
        {
            var lines = Enumerable.Repeat("0 0 0", 27).ToArray();
            // Line 22 of a table of 3: red 1, green 1, blue 2.
            lines[22] = "0.25 0.5 0.75";

            var file = ReadText("LUT_3D_SIZE 3\n" + string.Join("\n", lines));

            Assert.Equal(new[] { 0.25f, 0.5f, 0.75f, 1f }, TexelAt(file, 1 + 2 * 3, 1));
        }

        [Fact]
        public void Read_CommentsATitleAndEmptyLines_SkipsThem()
        {
            var file = ReadText("# made by a colorist\nTITLE \"Look 1 2 3\"\n\n" + Identity2.Replace("1 1 1\n", "1 1 1 # white\n"));

            Assert.Equal(string.Empty, file.Error);
            Assert.Equal(new float[] { 1, 1, 1, 1 }, TexelAt(file, 3, 1));
        }

        [Fact]
        public void Read_ABomAndCrlf_ReadsTheFile()
        {
            using var folder = TempFolder.Create("cube");
            var path = folder.PathOf("look.cube");
            File.WriteAllText(path, Identity2.Replace("\n", "\r\n"), new UTF8Encoding(true));

            var file = CubeLutReader.Read(path);

            Assert.Equal(string.Empty, file.Error);
            Assert.Equal(2, file.Size);
        }

        [Fact]
        public void Read_UnderACommaCulture_ReadsTheDotAsTheDecimalSign()
        {
            var culture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
            try
            {
                var file = ReadText(Identity2.Replace("1 1 1\n", "0.5 0.5 0.5\n"));

                Assert.Equal(new[] { 0.5f, 0.5f, 0.5f, 1f }, TexelAt(file, 3, 1));
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        [Fact]
        public void Read_AnUnknownKeyword_SkipsIt()
        {
            var file = ReadText("LUT_IN_VIDEO_RANGE\n" + Identity2);

            Assert.Equal(string.Empty, file.Error);
        }

        [Fact]
        public void Read_ADomainAndAnInputRangeOf0To1_ReadsTheFile()
        {
            var file = ReadText("DOMAIN_MIN 0 0 0\nDOMAIN_MAX 1.0 1.0 1.0\nLUT_3D_INPUT_RANGE 0 1\n" + Identity2);

            Assert.Equal(string.Empty, file.Error);
        }

        [Theory]
        [InlineData("0 0 0\n1 0 0\n0 1 0\n1 1 0\n0 0 1\n1 0 1\n0 1 1\n1 1 1\n")]
        [InlineData("LUT_1D_SIZE 2\n0 0 0\n1 1 1\n")]
        [InlineData("LUT_3D_SIZE 129\n")]
        [InlineData("LUT_3D_SIZE 1\n0 0 0\n")]
        [InlineData("LUT_3D_SIZE two\n")]
        [InlineData("LUT_3D_SIZE 2\n0 0 0\n1 1 1\n")]
        [InlineData("LUT_3D_SIZE 2\n0 0 0\n1 0 0\n0 1 0\n1 1 0\n0 0 1\n1 0 1\n0 1 1\n1 1 x\n")]
        [InlineData("LUT_3D_SIZE 2\n0 0 0\n1 0 0\n0 1 0\n1 1 0\n0 0 1\n1 0 1\n0 1 1\n1,0 1,0 1,0\n")]
        [InlineData("LUT_3D_SIZE 2\n0 0\n")]
        [InlineData("DOMAIN_MIN -1 -1 -1\n" + Identity2)]
        [InlineData("DOMAIN_MAX 2 2 2\n" + Identity2)]
        [InlineData("LUT_3D_INPUT_RANGE 0 4\n" + Identity2)]
        public void Read_ABadFile_GivesAnErrorAndNoColors(string text)
        {
            var file = ReadText(text);

            Assert.NotEqual(string.Empty, file.Error);
            Assert.Equal(0, file.Size);
            Assert.Equal(0, file.Colors.Count);
        }

        [Fact]
        public void Read_ASizeOf129_NamesTheLimit()
        {
            var file = ReadText("LUT_3D_SIZE 129\n");

            Assert.Contains("128", file.Error);
        }

        [Fact]
        public void Read_ATableLineBeforeTheSize_NamesTheLineAndTheSize()
        {
            var file = ReadText("0 0 0\n" + Identity2);

            Assert.Equal("line 1: a line of the table comes before LUT_3D_SIZE", file.Error);
            Assert.Equal(0, file.Colors.Count);
        }

        [Fact]
        public void Read_AMissingFile_GivesAnError()
        {
            using var folder = TempFolder.PathOnly("cube");

            var file = CubeLutReader.Read(folder.PathOf("none.cube"));

            Assert.NotEqual(string.Empty, file.Error);
        }
    }
}
