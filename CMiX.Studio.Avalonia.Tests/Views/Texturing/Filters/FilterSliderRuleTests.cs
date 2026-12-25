// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Filters;

// A float value from 0 to 1 of a filter is a SliderModulatable. A drag value has another range.
// A stitched group of a filter holds only sliders, or no slider.
public class FilterSliderRuleTests
{
    private const string FiltersFolder = "CMiX.Studio.Avalonia/Views/Texturing/Filters";
    private const string PanelFilterFile = "CMiX.Studio.Avalonia/Views/Texturing/PanelFilter.axaml";
    private const string StitchedGroup = "StackPanelPositioned";
    private const string Slider = "SliderModulatable";

    // The group is the only content of its expander: no panel spaces the pieces of a cut.
    private static readonly string[] Allowed =
    {
        "CartesianToPolar.axaml: DragValueModulatable, DragValueModulatable, SliderModulatable",
    };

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

    private static IEnumerable<string> GroupsWithASliderAndAnotherKind()
    {
        var root = SourceTree.Root();
        var files = Directory.GetFiles(Path.Combine(root, FiltersFolder), "*.axaml").Append(Path.Combine(root, PanelFilterFile));
        foreach (var file in files)
        {
            foreach (var group in XDocument.Load(file).Descendants().Where(element => element.Name.LocalName == StitchedGroup))
            {
                var children = group.Elements().Select(child => child.Name.LocalName).ToList();
                if (!children.Contains(Slider) || children.All(child => child == Slider))
                    continue;

                yield return $"{Path.GetFileName(file)}: {string.Join(", ", children)}";
            }
        }
    }

    [Fact]
    public void Scan_EveryStitchedGroupWithASliderOfAFilter_HoldsOnlySliders()
    {
        var wrong = GroupsWithASliderAndAnotherKind().Except(Allowed).ToList();

        Assert.True(wrong.Count == 0,
            "Cut the group between a slider and another kind of control:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Scan_EveryDragValueFrom0To1OfAFilter_IsNotFound()
    {
        var wrong = DragValuesFrom0To1().ToList();

        Assert.True(wrong.Count == 0,
            "Use a SliderModulatable without limits for a value from 0 to 1:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }
}
