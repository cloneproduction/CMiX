// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Filters;

// A float value from 0 to 1 of a filter is a SliderModulatable. A drag value has another range.
public class FilterSliderRuleTests
{
    private const string FiltersFolder = "CMiX.Studio.Avalonia/Views/Texturing/Filters";

    private static readonly Regex Comment = new("<!--.*?-->", RegexOptions.Singleline | RegexOptions.Compiled);
    private static readonly Regex DragValue = new(@"<(?:[\w.]+:)?DragValueModulatable((?:\s+[\w:.]+\s*=\s*""[^""]*"")*)\s*/?>", RegexOptions.Compiled);
    private static readonly Regex Minimum0 = new(@"\sMinimum\s*=\s*""0(?:\.0)?""", RegexOptions.Compiled);
    private static readonly Regex Maximum1 = new(@"\sMaximum\s*=\s*""1(?:\.0)?""", RegexOptions.Compiled);
    private static readonly Regex Binding = new(@"\sDataContext\s*=\s*""([^""]*)""", RegexOptions.Compiled);

    private static IEnumerable<string> DragValuesFrom0To1()
    {
        var folder = Path.Combine(SourceTree.Root(), FiltersFolder);
        foreach (var file in Directory.GetFiles(folder, "*.axaml"))
        {
            var text = Comment.Replace(File.ReadAllText(file), "");
            foreach (Match element in DragValue.Matches(text))
            {
                var attributes = element.Groups[1].Value;
                if (!Minimum0.IsMatch(attributes) || !Maximum1.IsMatch(attributes))
                    continue;

                yield return $"{Path.GetFileName(file)}: {Binding.Match(attributes).Groups[1].Value}";
            }
        }
    }

    [Fact]
    public void Scan_EveryDragValueFrom0To1OfAFilter_IsNotFound()
    {
        var wrong = DragValuesFrom0To1().ToList();

        Assert.True(wrong.Count == 0,
            "Use a SliderModulatable without limits for a value from 0 to 1:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }
}
