// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// The inspector gives every item its margin, so a view of an item does not use the padding of a panel or of a section.
// The views of Views/Shell are the panels that hold the items, so they are not checked.
public class ViewMarginTests
{
    private static readonly Regex Token = new(@"\b(PaddingSection|PaddingPanel)\b", RegexOptions.Compiled);

    private static string Relative(string file) => SourceTree.Relative(file).Replace('\\', '/');

    private static bool IsSpace(string? property) =>
        property is not null && Regex.IsMatch(property, @"\b(Padding|Margin)\)?$");

    // The space is an attribute, a setter or an element, as Border.Padding.
    private static bool SetsAMargin(XElement element)
    {
        if (element.Attributes().Any(attribute => IsSpace(attribute.Name.LocalName) && Token.IsMatch(attribute.Value)))
            return true;

        var property = element.Name.LocalName;
        if (property == "Setter")
            property = (string?)element.Attribute("Property");
        return IsSpace(property) && Token.IsMatch(element.ToString());
    }

    private static IEnumerable<int> LinesWithAMargin(XDocument view) =>
        view.Descendants().Where(SetsAMargin).Select(element => ((IXmlLineInfo)element).LineNumber);

    [Fact]
    public void Scan_ViewsOutsideTheShell_SetNoMarginOfTheirOwn()
    {
        var files = SourceTree.AxamlFiles()
            .Where(file => Relative(file).StartsWith("CMiX.Studio.Avalonia/Views/", StringComparison.Ordinal))
            .Where(file => !Relative(file).StartsWith("CMiX.Studio.Avalonia/Views/Shell/", StringComparison.Ordinal))
            .ToList();
        var wrong = files.SelectMany(file => LinesWithAMargin(XDocument.Load(file, LoadOptions.SetLineInfo)).Select(line => $"{Relative(file)}:{line}")).ToList();

        Assert.NotEmpty(files);
        Assert.True(wrong.Count == 0, "The inspector gives the margin of an item. Remove the padding of the view:"
            + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    [Theory]
    [InlineData("<Border Padding='{DynamicResource PaddingSection}' />", 1)]
    [InlineData("<Border Margin='{StaticResource PaddingPanel}' />", 1)]
    [InlineData("<Setter Property='Padding' Value='{DynamicResource PaddingSection}' />", 1)]
    [InlineData("<Setter Value='{DynamicResource PaddingPanel}' Property='Margin' />", 1)]
    [InlineData("<Border><Border.Padding><DynamicResource ResourceKey='PaddingSection' /></Border.Padding></Border>", 1)]
    [InlineData("<Border Padding='{DynamicResource PaddingContent}' />", 0)]
    [InlineData("<Border Padding='{DynamicResource PaddingPanels}' />", 0)]
    public void Scan_OneElement_FindsOnlyTheMarginOfAnItem(string element, int count) =>
        Assert.Equal(count, LinesWithAMargin(XDocument.Parse(element, LoadOptions.SetLineInfo)).Count());
}
