// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests;

public class FileSizeTests
{
    private const int MaxLines = 250;

    [Fact]
    public void Scan_EverySourceFile_HasAtMost250Lines()
    {
        var problems = new List<string>();
        var files = SourceTree.Files("CMiX.Hap").Concat(SourceTree.Files("CMiX.Hap.Nodes"))
            .Concat(SourceTree.Files("CMiX.Hap.Tests"));
        foreach (var file in files)
        {
            var lines = File.ReadAllLines(file).Length;
            if (lines > MaxLines)
                problems.Add($"{SourceTree.Relative(file)}: {lines} lines");
        }
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }
}
