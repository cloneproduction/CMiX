// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing;

// An enum value of a texture view is a ComboBoxEnumValue. A list or a combo box written by hand needs a line in Allowed.
public class EnumRowRuleTests
{
    private const string TexturingFolder = "CMiX.Studio.Avalonia/Views/Texturing";

    private static readonly Regex Comment = new("<!--.*?-->", RegexOptions.Singleline | RegexOptions.Compiled);
    private static readonly Regex Row = new(@"<(?:[\w.]+:)?(?:ListBoxCaptioned|ComboBoxCaptioned)((?:\s+[\w:.]+\s*=\s*""[^""]*"")*)\s*/?>", RegexOptions.Compiled);
    private static readonly Regex Selection = new(@"\s(?:SelectedItem|SelectedValue)\s*=\s*""\{Binding\s+(?:Path=)?([\w.]+)\.Value\s*[,}]", RegexOptions.Compiled);

    private const string NoLabelYet = "The value has no label yet: a ComboBoxEnumValue shows an empty caption.";
    private const string HasGroups = "The list shows the blend modes in groups. A ComboBoxEnumValue has no groups.";

    // A file under Views/Texturing, the value of the row, and why the row stays written by hand.
    private static readonly (string File, string Value, string Reason)[] Allowed =
    [
        ("Filters/Spreading.axaml", "TapBlend", HasGroups),
        ("Filters/TransformTexture.axaml", "SampleMode", NoLabelYet),
        ("MaskTexture.axaml", "MaskChannel", NoLabelYet),
        ("PanelFilter.axaml", "Blend.BlendMode", HasGroups),
        ("PanelFilter.axaml", "SampleMode", NoLabelYet),
        ("SamplerState.axaml", "AddressU", NoLabelYet),
        ("SamplerState.axaml", "AddressV", NoLabelYet),
        ("Sources/TypeWriter.axaml", "FontFamily", "The value is the name of a font, not an enum."),
    ];

    private static IEnumerable<(string File, string Value)> RowsByHand()
    {
        var folder = Path.Combine(SourceTree.Root(), TexturingFolder);
        foreach (var file in Directory.GetFiles(folder, "*.axaml", SearchOption.AllDirectories))
        {
            var text = Comment.Replace(File.ReadAllText(file), "");
            foreach (Match row in Row.Matches(text))
            {
                var selection = Selection.Match(row.Groups[1].Value);
                if (!selection.Success)
                    continue;

                yield return (Path.GetRelativePath(folder, file).Replace('\\', '/'), selection.Groups[1].Value);
            }
        }
    }

    [Fact]
    public void Scan_EveryEnumRowOfATextureView_IsAComboBoxEnumValue()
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
