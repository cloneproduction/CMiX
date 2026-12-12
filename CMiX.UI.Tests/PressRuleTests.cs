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
    // A control in a temporary mode implements IModeTemporary and ends it with PressEndsMode.
    // A read of the right button in the code of CMiX.UI or of the Studio fails this test, unless it is in the list below with its reason.
    public class PressRuleTests
    {
        private static readonly string[] Projects = { "CMiX.UI", "CMiX.Studio.Avalonia" };

        private static readonly Regex RightButton = new(@"\b(IsRightButtonPressed|RightButtonPressed|MouseButton\.Right)\b", RegexOptions.Compiled);

        // A file (the end of its path), a stable part of the line, and why it reads the right button.
        // The test fails for an entry that no longer matches a line.
        private static readonly (string File, string Text, string Reason)[] Allowed =
        {
            ("CMiX.UI/Modes/PressEndsMode.cs", "if (properties.IsRightButtonPressed)", "this is the rule: a right press cancels the mode"),
            ("CMiX.UI/Modes/PressEndsMode.cs", "PointerUpdateKind != PointerUpdateKind.RightButtonPressed", "the rule while the left button is held: Avalonia raises that right press as a move"),
            ("CMiX.UI/Popups/Input/OutsideClick.cs", "if (e.GetCurrentPoint(root).Properties.IsRightButtonPressed)", "a press outside a popup ends the modes in it, a left press commits and a right press cancels"),
            ("CMiX.UI/Popups/Input/PopupPressDrag.cs", "!properties.IsLeftButtonPressed && !properties.IsRightButtonPressed", "a right press can open the context menu when nothing took it"),
            ("CMiX.UI/Popups/Input/PopupPressDrag.cs", "!e.GetCurrentPoint(root).Properties.IsRightButtonPressed", "the context menu opens on a right press when nothing took it"),
            ("CMiX.UI/Controls/Number/DragValue.cs", "_contextMenuGuard.PointerPressed(e.GetCurrentPoint(this).Properties.IsRightButtonPressed)", "ContextMenuGuard opens the Reset menu when no mode is on"),
            ("CMiX.UI/Controls/Number/SliderCMiX.cs", "_contextMenuGuard.PointerPressed(e.GetCurrentPoint(this).Properties.IsRightButtonPressed)", "ContextMenuGuard opens the Reset menu when no mode is on"),
        };

        // The compiler writes the path of this file into the test assembly, so the scan finds the source from any output folder.
        private static string ThisFile([CallerFilePath] string path = "") => path;

        private static string Root()
        {
            var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, ".."));
            if (!File.Exists(Path.Combine(root, "CMiX.UI", "CMiX.UI.csproj")))
                throw new DirectoryNotFoundException("The folder CMiX.UI was not found above " + ThisFile());

            return root;
        }

        private static IEnumerable<(string File, string Line)> Hits()
        {
            var root = Root();
            var files = Projects
                .SelectMany(project => Directory.EnumerateFiles(Path.Combine(root, project), "*.cs", SearchOption.AllDirectories))
                .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                         && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar));

            foreach (var file in files)
            {
                var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
                foreach (var line in File.ReadLines(file))
                {
                    if (RightButton.IsMatch(line))
                        yield return (relative, line.Trim());
                }
            }
        }

        private static bool Matches((string File, string Line) hit, (string File, string Text, string Reason) entry) =>
            hit.File.EndsWith(entry.File, StringComparison.Ordinal) && hit.Line.Contains(entry.Text, StringComparison.Ordinal);

        [Fact]
        public void Scan_EveryReadOfTheRightButton_IsInTheAllowedList()
        {
            var all = Hits().ToList();
            var wrong = all.Where(hit => !Allowed.Any(entry => Matches(hit, entry))).Select(hit => $"{hit.Line} in {hit.File}").ToList();

            Assert.True(all.Count >= Allowed.Length, "The scan found fewer lines than the list allows. The scan is broken.");
            Assert.True(wrong.Count == 0,
                "Implement IModeTemporary and end the mode with PressEndsMode, or add the line to the list with its reason:"
                + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        [Fact]
        public void Allowed_EveryEntry_IsStillInTheFiles()
        {
            var all = Hits().ToList();
            var stale = Allowed
                .Where(entry => !all.Any(hit => Matches(hit, entry)))
                .Select(entry => $"{entry.Text} in {entry.File}")
                .ToList();

            Assert.True(stale.Count == 0, "Take these out of the list, they are gone from the files:" + Environment.NewLine + string.Join(Environment.NewLine, stale));
        }
    }
}
