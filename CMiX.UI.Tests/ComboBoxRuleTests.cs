// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Xunit;

namespace CMiX.UI.Tests
{
    public class ComboBoxRuleTests
    {
        private static readonly string[] Projects = { "CMiX.UI", "CMiX.Studio.Avalonia" };
        private static readonly Regex PlainComboBoxTag = new(@"<ComboBox[\s>/]", RegexOptions.Compiled);

        // The compiler writes the path of this file into the test assembly, so the scan finds the source tree.
        private static string ThisFile([CallerFilePath] string path = "") => path;

        private static string Root()
        {
            var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, ".."));
            if (!File.Exists(Path.Combine(root, "CMiX.UI", "CMiX.UI.csproj")))
                throw new DirectoryNotFoundException("The folder CMiX.UI was not found above " + ThisFile());

            return root;
        }

        [Fact]
        public void Scan_EveryComboBoxOfTheViews_IsAComboBoxCMiX()
        {
            var root = Root();
            var separator = Path.DirectorySeparatorChar;
            var wrong = Projects
                .SelectMany(project => Directory.EnumerateFiles(Path.Combine(root, project), "*.axaml", SearchOption.AllDirectories))
                .Where(f => !f.Contains(separator + "obj" + separator) && !f.Contains(separator + "bin" + separator))
                .Where(f => PlainComboBoxTag.IsMatch(File.ReadAllText(f)))
                .Select(f => Path.GetRelativePath(root, f))
                .ToList();

            Assert.True(wrong.Count == 0, "Use ui:ComboBoxCMiX instead of ComboBox in:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }
    }
}
