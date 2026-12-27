// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views;

// A combo box of an enum value is a ComboBoxEnumValue. One written by hand needs a line in Allowed.
// A texture view shows no row of buttons for an enum value, so there the rule also reads each ListBoxCaptioned.
public class EnumRowRuleTests
{
    private const string ViewsFolder = "CMiX.Studio.Avalonia/Views";
    private const string TexturingFolder = "Texturing/";

    private static readonly Regex Comment = new("<!--.*?-->", RegexOptions.Singleline | RegexOptions.Compiled);
    private static readonly Regex Row = new(@"<(?:[\w.]+:)?(?<control>ListBoxCaptioned|ComboBoxCaptioned)(?<attributes>(?:\s+[\w:.]+\s*=\s*""[^""]*"")*)\s*/?>", RegexOptions.Compiled);
    private static readonly Regex Selection = new(@"\s(?:SelectedItem|SelectedValue)\s*=\s*""\{Binding\s+(?:Path=)?([\w.]+)\.Value\s*[,}]", RegexOptions.Compiled);

    private const string HasGroups = "The list shows the blend modes in groups. A ComboBoxEnumValue has no groups.";
    private const string HasIcons = "The list shows icons.";

    // A file under Views, the value of the row, and why the row stays written by hand.
    private static readonly (string File, string Value, string Reason)[] Allowed =
    [
        ("Assets/Mesh/Mesh.axaml", "MeshTypeSelector", HasIcons),
        ("Compositing/SettingsComposableCompositing.axaml", "Compositing.BlendMode", HasGroups),
        ("Entities/TextEntity.axaml", "Anchor", HasIcons),
        ("Texturing/Filters/Spreading.axaml", "TapBlend", HasGroups),
        ("Texturing/PanelFilter.axaml", "Blend.BlendMode", HasGroups),
    ];

    private static bool IsInTheRule(string file, string control) =>
        control == "ComboBoxCaptioned" || file.StartsWith(TexturingFolder, StringComparison.Ordinal);

    private static IEnumerable<(string File, string Value)> RowsByHand()
    {
        var folder = Path.Combine(SourceTree.Root(), ViewsFolder);
        foreach (var file in Directory.GetFiles(folder, "*.axaml", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(folder, file).Replace('\\', '/');
            var text = Comment.Replace(File.ReadAllText(file), "");
            foreach (Match row in Row.Matches(text))
            {
                var selection = Selection.Match(row.Groups["attributes"].Value);
                if (!selection.Success || !IsInTheRule(relative, row.Groups["control"].Value))
                    continue;

                yield return (relative, selection.Groups[1].Value);
            }
        }
    }

    [Fact]
    public void Scan_EveryEnumRow_IsAComboBoxEnumValue()
    {
        var wrong = RowsByHand()
            .Where(row => !Allowed.Any(a => a.File == row.File && a.Value == row.Value))
            .Select(row => $"{row.Value} in {row.File}")
            .ToList();

        Assert.True(wrong.Count == 0,
            "Use a ComboBoxEnumValue, or add the row to the list with its reason:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Allowed_EveryEntry_IsStillInTheFiles()
    {
        var rows = RowsByHand().ToList();
        var stale = Allowed
            .Where(a => !rows.Contains((a.File, a.Value)))
            .Select(a => $"{a.Value} in {a.File}")
            .ToList();

        Assert.True(stale.Count == 0,
            "Take these out of the list, they are gone from the files:" + Environment.NewLine + string.Join(Environment.NewLine, stale));
    }
}
