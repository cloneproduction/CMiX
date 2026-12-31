// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// ScreenFromVisual of Avalonia 11.3 gives the wrong screen for a control far in its parent. PopupAnchoring.WorkingAreaOf takes a point.
public class ScreenRuleTests
{
    private static readonly Regex Call = new(@"\.\s*ScreenFromVisual\s*\(");

    [Fact]
    public void Scan_TheCode_NeverCallsScreenFromVisual()
    {
        var found = SourceTree.CSharpFiles()
            .Where(file => Call.IsMatch(File.ReadAllText(file)))
            .Select(SourceTree.Relative)
            .ToList();

        Assert.True(found.Count == 0, "These files call ScreenFromVisual: " + string.Join(", ", found));
    }
}
