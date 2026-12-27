// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// A {TemplateBinding} inside {ui:Text ...} gives an empty text, with no error.
public class TextExtensionRuleTests
{
    private const string RightForm = "{Binding Caption, RelativeSource={RelativeSource TemplatedParent}}";

    private static readonly Regex Comment = new("<!--.*?-->", RegexOptions.Singleline | RegexOptions.Compiled);
    private static readonly Regex TemplateBindingInText = new(@"\{ui:Text\s[^""]*\{\s*TemplateBinding\b[^""]*", RegexOptions.Compiled);

    private static IEnumerable<string> WrongForms(string axaml) =>
        TemplateBindingInText.Matches(Comment.Replace(axaml, "")).Select(match => match.Value);

    [Fact]
    public void Scan_TemplateBindingInsideText_IsNotFound()
    {
        var files = SourceTree.AxamlFiles().ToList();

        var wrong = files.SelectMany(file => WrongForms(File.ReadAllText(file))
            .Select(form => $"{SourceTree.Relative(file)}: {form}")).ToList();

        Assert.True(files.Count > 100, "Too few files were found. The scan is broken.");
        Assert.True(wrong.Count == 0, $"Write {RightForm} and not {{TemplateBinding Caption}} inside {{ui:Text ...}}:"
            + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    [Theory]
    [InlineData("""<TextBlock Text="{ui:Text {TemplateBinding Caption}}" />""")]
    [InlineData("""<TextBlock Text="{ui:Text  { TemplateBinding Caption}}" />""")]
    [InlineData("""<TextBlock Text="{ui:Text 'Clock source: {0}', Value={TemplateBinding Caption}}" />""")]
    [InlineData("<TextBlock Text=\"{ui:Text\r\n    {TemplateBinding Caption}}\" />")]
    public void WrongForms_TemplateBindingInsideText_IsFound(string axaml)
    {
        Assert.Single(WrongForms(axaml));
    }

    [Theory]
    [InlineData("""<TextBlock Text="{ui:Text Play}" Tag="{TemplateBinding Caption}" />""")]
    [InlineData("""<TextBlock Text="{TemplateBinding Caption}" ToolTip.Tip="{ui:Text Play}" />""")]
    [InlineData("""<TextBlock Text="{ui:Text {Binding Caption, RelativeSource={RelativeSource TemplatedParent}}}" />""")]
    [InlineData("""<!-- Text="{ui:Text {TemplateBinding Caption}}" -->""")]
    public void WrongForms_OtherForm_IsNotFound(string axaml)
    {
        Assert.Empty(WrongForms(axaml));
    }
}
