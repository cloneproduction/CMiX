// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// Every text and icon has one shadow: the effect, or the copy that the control draws.
// The effect costs a layer of the graphics card for each text, so a view uses a TextBlockShadowed.
public class TextShadowRuleTests
{
    // The page Sync of the Preferences has 12, the most of all views.
    private const int MostEffects = 12;

    private static readonly string[] SlowTexts = ["TextBlock", "AccessText", "SelectableTextBlock"];

    private static readonly string[] ShadowedParts = ["TextBlockShadowed", "TextBlockHighlighted", "TextBlockTrimmed", "TextOutlined", "AppIcon"];

    // The end of the path of a file with its text, and why this text keeps the effect.
    private static readonly Dictionary<string, string> Allowed = new()
    {
        ["ControlThemes/Menu/ContextMenu.axaml AccessText"] = "It draws the line under its access key itself. An open menu has some tens of entries.",
        ["Templates/DataTemplateText.axaml AccessText"] = "It draws the line under its access key itself. The template is for the text of a button and of a menu.",
    };

    // "new TextBlock", or a field, a property or a method of this type that makes it with "new()".
    private static readonly Regex SlowTextInCode = new(
        @"\bnew\s+([\w.:]+\.)?(TextBlock|AccessText|SelectableTextBlock)\b|\b(TextBlock|AccessText|SelectableTextBlock)\s+\w+\s*(\([^)]*\)|\{[^}]*\})?\s*=>?\s*new\s*\(", RegexOptions.Compiled);
    private static readonly Regex ClassOfASlowText = new(
        @"\bclass (?!TextBlockShadowed\b)\w+(<[^>]*>)?(\([^)]*\))?\s*:\s*([\w.:]+\.)?(TextBlock|AccessText|SelectableTextBlock)\b", RegexOptions.Compiled);
    private static readonly Regex LineUnderAText = new(@"\bTextDecoration|\bUnderline\b", RegexOptions.Compiled);

    private static string Relative(string file) => SourceTree.Relative(file).Replace('\\', '/');

    private static List<(string Place, XElement Element)> ElementsOfTheViews(string[] names) =>
        SourceTree.AxamlFiles()
            .SelectMany(file => XDocument.Load(file, LoadOptions.SetLineInfo).Descendants()
                .Where(element => names.Contains(element.Name.LocalName))
                .Select(element => ($"{Relative(file)}:{((IXmlLineInfo)element).LineNumber}", element)))
            .ToList();

    private static List<string> SlowTextsOfTheViews() =>
        ElementsOfTheViews(SlowTexts).Select(text => $"{text.Place} {text.Element.Name.LocalName}").ToList();

    private static bool IsEntry(string text, string entry) => Regex.Replace(text, @":\d+ ", " ").EndsWith(entry);

    private static List<string> LinesWith(IEnumerable<string> files, params Regex[] patterns)
    {
        var found = new List<string>();
        foreach (var file in files)
        {
            var code = File.ReadAllText(file);
            found.AddRange(patterns.SelectMany(pattern => pattern.Matches(code)).Select(match => $"{Relative(file)}:{code.Take(match.Index).Count(letter => letter == '\n') + 1}"));
        }
        return found;
    }

    private static void AssertNone(List<string> wrong, string advice) =>
        Assert.True(wrong.Count == 0, advice + Environment.NewLine + string.Join(Environment.NewLine, wrong));

    [Fact]
    public void Scan_ATextWithTheEffectInAView_IsNotFound() =>
        AssertNone(SlowTextsOfTheViews().Where(text => !Allowed.Keys.Any(entry => IsEntry(text, entry))).ToList(), "Use a ui:TextBlockShadowed here:");

    [Fact]
    public void Allowed_EveryEntry_IsStillInTheFiles()
    {
        var texts = SlowTextsOfTheViews();

        Assert.Empty(Allowed.Keys.Where(entry => !texts.Any(text => IsEntry(text, entry))));
    }

    // An effect gives a second shadow. A clip cuts the shadow under a g.
    [Fact]
    public void Scan_AnEffectOrAClipOnAShadowedPart_IsNotFound()
    {
        var wrong = ElementsOfTheViews(ShadowedParts)
            .Where(part => part.Element.Attributes().Any(attribute => attribute.Name.LocalName is "Effect" or "ClipToBounds"))
            .Select(part => part.Place)
            .ToList();

        AssertNone(wrong, "This part draws its shadow itself. Remove Effect and ClipToBounds here:");
    }

    [Fact]
    public void Scan_ATextWithTheEffectInTheCode_IsNotFound() =>
        AssertNone(LinesWith(SourceTree.CSharpFiles(), SlowTextInCode, ClassOfASlowText), "Use a TextBlockShadowed here:");

    [Theory]
    [InlineData("var key = new TextBlock();")]
    [InlineData("var key = new Avalonia.Controls.TextBlock { Text = name };")]
    [InlineData("private readonly TextBlock role = new();")]
    [InlineData("public TextBlock Role { get; } = new() { Text = name };")]
    [InlineData("private static TextBlock TextOf(string text) =>\r\n        new() { Text = text };")]
    [InlineData("public class Name : TextBlock")]
    [InlineData("public class Name<T>(string text): TextBlock")]
    public void Match_AFormOfATextWithTheEffect_IsFound(string code) =>
        Assert.True(SlowTextInCode.IsMatch(code) || ClassOfASlowText.IsMatch(code));

    // The copy holds the letters only, so a line under a text has no shadow.
    [Fact]
    public void Scan_ALineUnderAText_IsNotFound() =>
        AssertNone(LinesWith(SourceTree.AxamlFiles().Concat(SourceTree.CSharpFiles()), LineUnderAText), "TextShadow draws no shadow for a line under a text. Add it there first:");

    // GapRuleTests opens every view, inspector and page of the Preferences, and calls this for each.
    internal static void AssertShadows(string name, Control view)
    {
        var parts = view.GetVisualDescendants().OfType<Control>()
            .Where(part => part is TextBlock or TextPresenter or TextOutlined or AppIcon && part.IsEffectivelyVisible)
            .ToList();
        var wrong = parts.Where(part => part.Effect is null == TextShadow.GetBrush(part) is null).Select(part => $"{part.GetType().Name} {part.Name}").ToList();
        var effects = parts.Count(part => part.Effect is not null);

        AssertNone(wrong, $"{name}: these have no shadow or two:");
        Assert.True(effects <= MostEffects, $"{name}: {effects} texts have the slow effect, and {MostEffects} is the most. Show a string of a list with a TextBlockShadowed in an ItemTemplate.");
    }

    [AvaloniaFact]
    public void Show_TheMainWindow_EveryTextAndIconHasOneShadow()
    {
        using var windows = new TestWindows();
        var shown = windows.ShowMainWindow();
        TestServiceProviderFactory.Pump();

        Assert.True(shown.Window.GetVisualDescendants().OfType<TextBlock>().Count() > 10, "The window shows almost no text. The test is broken.");
        AssertShadows("MainWindow", shown.Window);
    }
}
