// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Xunit;

namespace CMiX.UI.Tests
{
    // A control writes its own value with SetCurrentValue. A plain write is a local value, and a local value hides the
    // binding of a template that holds the control, so the control stops following its owner.
    // A write of Value, IsEditing or Text as a plain assignment in a control of CMiX.UI fails this test.
    public class CurrentValueRuleTests
    {
        private static readonly Regex PlainWrite = new(@"^\s+(Value|IsEditing|Text) = ", RegexOptions.Compiled);

        // The compiler writes the path of this file into the test assembly, so the scan finds the source from any output folder.
        private static string ThisFile([CallerFilePath] string path = "") => path;

        private static string ControlsFolder()
        {
            var folder = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, "..", "CMiX.UI", "Controls"));
            if (!Directory.Exists(folder))
                throw new DirectoryNotFoundException("The folder CMiX.UI/Controls was not found above " + ThisFile());

            return folder;
        }

        private static IEnumerable<string> Hits()
        {
            var folder = ControlsFolder();
            foreach (var file in Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(folder, file).Replace('\\', '/');
                foreach (var line in File.ReadLines(file))
                {
                    if (PlainWrite.IsMatch(line))
                        yield return $"{line.Trim()} in {relative}";
                }
            }
        }

        [Fact]
        public void Scan_EveryWriteOfAnOwnValue_UsesSetCurrentValue()
        {
            var wrong = Hits().ToList();

            Assert.True(wrong.Count == 0,
                "Write the property with SetCurrentValue(…Property, value), so a template binding keeps driving it:"
                + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }
    }
}
