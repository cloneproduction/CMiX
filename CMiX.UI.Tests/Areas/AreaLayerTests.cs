// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.CompilerServices;
using Xunit;

namespace CMiX.UI.Tests.Areas
{
    public class AreaLayerTests
    {
        // The compiler writes the path of this file into the test assembly, so the test finds the source files.
        private static string ThisFile([CallerFilePath] string path = "") => path;

        private static string AreasFolder()
        {
            var folder = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, "..", "..", "CMiX.UI", "Areas"));
            if (!Directory.Exists(folder))
                throw new DirectoryNotFoundException("The folder CMiX.UI/Areas was not found next to " + ThisFile());

            return folder;
        }

        [Theory]
        [InlineData("Tree")]
        [InlineData("Layout")]
        public void SourceFiles_OfTheFolder_NeverNamePanelAreas(string layer)
        {
            var files = Directory.EnumerateFiles(Path.Combine(AreasFolder(), layer), "*.cs", SearchOption.AllDirectories).ToList();

            var violations = files.Where(f => File.ReadAllText(f).Contains("PanelAreas")).ToList();

            Assert.NotEmpty(files);
            Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
        }
    }
}
