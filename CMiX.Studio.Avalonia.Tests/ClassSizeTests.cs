// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

public class ClassSizeTests
{
    // A class has one job. A class over the limit is in the list until it is split. A line can only go down or leave.
    // A new line or a higher ceiling needs a yes from the owner.
    // Not found: a class in two folders that share a namespace, a file XOfT.cs that holds a part of X, and members that move
    // to a base class or a static class with no job of its own.
    private const int Limit = 300;

    private static readonly (string Class, int Ceiling)[] Large =
    [
        ("CMiX.Studio.Avalonia/Tree/ProjectTree", 1200),
        ("CMiX.UI/Controls/Curves/EditorCurve", 875),
        ("CMiX.Core/Engine/RenderStepProcessor", 825),
        ("CMiX.UI/Popups/Placement/PopupSession", 675),
        ("CMiX.UI/Controls/Pickers/ListGroupedSearch", 575),
        ("CMiX.Studio.Avalonia/Shell/Networking/EngineList", 550),
        ("CMiX.Studio.Avalonia/Tree/Nodes/TreeNode", 525),
        ("CMiX.UI/Controls/Steps/EditorSteps", 500),
        ("CMiX.Foundation/Networking/PushPull", 500),
        ("CMiX.UI/Popups/Input/PopupPressDrag", 475),
        ("CMiX.Studio.Avalonia/Shell/Networking/NetworkStatus", 450),
        ("CMiX.Studio.Avalonia/Views/Tree/PanelTreeEntries", 425),
        ("CMiX.Foundation/Networking/SyncPeer", 400),
        ("CMiX.UI/Drag/ListBoxReorder", 375),
        ("CMiX.UI/Areas/PanelAreas", 375),
        ("CMiX.UI/Controls/ColorRamp/EditorRamp", 375),
        ("CMiX.Studio.Avalonia/Views/Shell/Menus/PanelAdd", 375),
        ("CMiX.Studio.Avalonia/Views/Shell/Keyboard/PanelFocusCycle", 375),
        ("CMiX.Core/Prefabs/Managers/PrefabManager", 350),
        ("CMiX.UI/Controls/Curves/CurveEdit", 350),
        ("CMiX.Studio.Avalonia/Views/Tree/Input/TreeMenus", 325),
        ("CMiX.UI/Controls/Number/DragValue", 325),
        ("CMiX.Studio.Avalonia/Preview/PreviewReceiver", 325),
        ("CMiX.UI/Controls/Collection/Card", 325),
    ];

    // The files of these classes count together. A new second file is no split: move a job into its own class.
    private static readonly (string Class, int Files)[] Split =
    [
        ("CMiX.Studio.Avalonia/Tree/ProjectTree", 7),
        ("CMiX.Studio.Avalonia/Tree/Nodes/TreeNode", 4),
        ("CMiX.Studio.Avalonia/Views/Tree/PanelTreeEntries", 2),
        ("CMiX.Studio.Avalonia/Shell/Networking/EngineList", 2),
        ("CMiX.Studio.Avalonia/Shell/Networking/EngineRow", 2),
    ];

    private const int CeilingStep = 25;
    private const int LargestGap = 50;

    private const string OtherSession =
        "If your step does not change this class, another session does. Report it and change nothing.";

    private sealed record SourceFile(string Name, int Lines);

    private sealed record ClassSize(string Class, int Lines, int Files);

    // The folder, then the name of the file before the first dot.
    private static string ClassOf(string file)
    {
        var name = file.Replace('\\', '/');
        return name[..name.IndexOf('.', name.LastIndexOf('/') + 1)];
    }

    private static List<ClassSize> Measure(IEnumerable<SourceFile> files) =>
        files.GroupBy(file => ClassOf(file.Name))
            .Select(group => new ClassSize(group.Key, group.Sum(file => file.Lines), group.Count()))
            .ToList();

    private static List<string> Failures(
        IReadOnlyList<ClassSize> classes, IReadOnlyDictionary<string, int> ceilings, IReadOnlyDictionary<string, int> counts)
    {
        var gone = ceilings.Keys.Union(counts.Keys)
            .Except(classes.Select(size => size.Class))
            .Select(name => new ClassSize(name, 0, 0));

        return classes.Concat(gone)
            .OrderBy(size => size.Class, StringComparer.Ordinal)
            .SelectMany(size => new[] { LinesFailure(size, ceilings), FilesFailure(size, counts) })
            .OfType<string>()
            .Select(failure => failure + Environment.NewLine + OtherSession)
            .ToList();
    }

    private static string? LinesFailure(ClassSize size, IReadOnlyDictionary<string, int> ceilings)
    {
        var name = Path.GetFileName(size.Class);
        var listed = ceilings.TryGetValue(size.Class, out var ceiling);

        if (!listed && size.Lines > Limit)
            return $"{name} has {size.Lines} lines, limit {Limit}. Move a job into its own class, or stop and ask the owner. Do not add it to Large.";
        if (!listed)
            return null;

        if (size.Files == 0)
            return $"{name} has no file. Take its line out of Large. If the class moved or has a new name, correct the line.";
        if (size.Lines <= Limit)
            return $"{name} has {size.Lines} lines, limit {Limit}. Take its line out of Large.";
        if (size.Lines > ceiling)
            return $"{name} has {size.Lines} lines, ceiling {ceiling}. Move a job into its own class, or stop and ask the owner. Do not raise the ceiling.";
        if (ceiling - size.Lines >= LargestGap)
            return $"{name} has {size.Lines} lines, ceiling {ceiling}. Lower the ceiling to {CeilingFor(size.Lines)}.";
        return null;
    }

    private static string? FilesFailure(ClassSize size, IReadOnlyDictionary<string, int> counts)
    {
        var name = Path.GetFileName(size.Class);
        var listed = counts.TryGetValue(size.Class, out var count);

        if (!listed && size.Files > 1)
            return $"{name} has {size.Files} files. Move a job into its own class, not into a second file. Do not add it to Split.";
        if (!listed)
            return null;

        if (size.Files == 0)
            return $"{name} has no file. Take its line out of Split. If the class moved or has a new name, correct the line.";
        if (size.Files == 1)
            return $"{name} has one file. Take its line out of Split.";
        if (size.Files > count)
            return $"{name} has {size.Files} files, count {count}. Move a job into its own class, not into a new file. Do not raise the count.";
        if (size.Files < count)
            return $"{name} has {size.Files} files, count {count}. Lower the count to {size.Files}.";
        return null;
    }

    private static int CeilingFor(int lines) => (lines + CeilingStep - 1) / CeilingStep * CeilingStep;

    [Fact]
    public void Scan_TheClassesOfTheProjects_FollowTheLists()
    {
        var files = SourceTree.CSharpFiles()
            .Select(file => new SourceFile(SourceTree.Relative(file), File.ReadLines(file).Count()))
            .ToList();
        var failures = Failures(
            Measure(files),
            Large.ToDictionary(entry => entry.Class, entry => entry.Ceiling),
            Split.ToDictionary(entry => entry.Class, entry => entry.Files));

        Assert.True(files.Count > 300, "The scan found too few files. The scan is broken.");
        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    // The files of the class X, the lines of each file, the ceiling in Large, the count in Split, and the failures.
    [Theory]
    [InlineData("X.cs", 300, null, null)]
    [InlineData("X.cs", 301, null, null,
        "X has 301 lines, limit 300. Move a job into its own class, or stop and ask the owner. Do not add it to Large.")]
    [InlineData("X.cs", 350, 350, null)]
    [InlineData("X.cs", 351, 350, null,
        "X has 351 lines, ceiling 350. Move a job into its own class, or stop and ask the owner. Do not raise the ceiling.")]
    [InlineData("X.cs", 301, 350, null)]
    [InlineData("X.cs", 325, 375, null, "X has 325 lines, ceiling 375. Lower the ceiling to 325.")]
    [InlineData("X.cs", 310, 375, null, "X has 310 lines, ceiling 375. Lower the ceiling to 325.")]
    [InlineData("X.cs", 300, 325, null, "X has 300 lines, limit 300. Take its line out of Large.")]
    [InlineData("", 0, 350, null,
        "X has no file. Take its line out of Large. If the class moved or has a new name, correct the line.")]
    [InlineData("X.cs X.Rows.cs", 160, null, null,
        "X has 320 lines, limit 300. Move a job into its own class, or stop and ask the owner. Do not add it to Large.",
        "X has 2 files. Move a job into its own class, not into a second file. Do not add it to Split.")]
    [InlineData("X.axaml.cs", 100, null, null)]
    [InlineData("X.cs X.A.cs X.B.cs X.C.cs X.D.cs X.E.cs X.F.cs", 30, null, 7)]
    [InlineData("X.cs X.A.cs X.B.cs X.C.cs X.D.cs X.E.cs X.F.cs X.G.cs", 30, null, 7,
        "X has 8 files, count 7. Move a job into its own class, not into a new file. Do not raise the count.")]
    [InlineData("X.cs X.A.cs X.B.cs X.C.cs X.D.cs X.E.cs", 30, null, 7, "X has 6 files, count 7. Lower the count to 6.")]
    [InlineData("X.cs", 100, null, 2, "X has one file. Take its line out of Split.")]
    [InlineData("", 0, null, 2,
        "X has no file. Take its line out of Split. If the class moved or has a new name, correct the line.")]
    public void Failures_AClassAndItsLines_SayWhatToDo(string files, int linesOfEach, int? ceiling, int? count, params string[] expected)
    {
        var classes = Measure(files.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(file => new SourceFile("CMiX.UI/Controls/" + file, linesOfEach)));

        var failures = Failures(classes, ListWith(ceiling), ListWith(count));

        Assert.Equal(expected.Select(failure => failure + Environment.NewLine + OtherSession), failures);
    }

    private static Dictionary<string, int> ListWith(int? number)
    {
        if (number is null)
            return [];

        return new Dictionary<string, int> { ["CMiX.UI/Controls/X"] = number.Value };
    }
}
