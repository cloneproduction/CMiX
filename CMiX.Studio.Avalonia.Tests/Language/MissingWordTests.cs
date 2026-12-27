// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Language;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Language;

// Each English text of CMiX has a Chinese word, or it is a name that stays in English, or it is in MissingWordTests.expected.txt.
// That file is next to this one. It gets shorter with each step of docs/plans/chinese-ui-plan.md.
public class MissingWordTests
{
    private const string WordsFile = "CMiX.Studio.Avalonia/Language/Texts.zh-Hans.resx";
    private const string ExpectedFile = "MissingWordTests.expected.txt";

    // A line break of a text is written as \n, so each text is one line.
    private static HashSet<string> Expected() =>
        File.ReadAllLines(Path.Combine(SourceTree.Root(), "CMiX.Studio.Avalonia.Tests", "Language", ExpectedFile))
            .Where(line => line.Length > 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static string LineOf(string text) => text.ReplaceLineEndings("\\n");

    // The table gives a text with no word back in English, with no context.
    private static bool IsMissing(ShownText text, TextTable table) =>
        !StaysInEnglish(text) && table.Of(text.English) == text.OnScreen;

    // Shift is the name of a key in a key hint, and a word of CMiX everywhere else.
    private static bool StaysInEnglish(ShownText text) =>
        NamesInEnglish.Contains(text.OnScreen) || (text.Source == ShownTexts.KeyHint && NamesInEnglish.IsGesture(text.OnScreen));

    // Upper and lower case are the same word. A line has no context: BlendMode|Screen is Screen.
    private static List<IGrouping<string, ShownText>> Missing(IEnumerable<ShownText> texts, TextTable table) =>
        texts.Where(text => IsMissing(text, table))
            .GroupBy(text => LineOf(text.OnScreen), StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static string Lines(IEnumerable<string> lines) => Environment.NewLine + string.Join(Environment.NewLine, lines.Order(StringComparer.OrdinalIgnoreCase));

    [AvaloniaFact]
    public void Words_EveryTextWithNoWord_IsInTheExpectedFile()
    {
        var expected = Expected();
        var texts = ShownTexts.All();

        var added = Missing(texts, LanguageChoice.Chinese.Table())
            .Where(text => !expected.Contains(text.Key))
            .Select(text => $"{text.Key}    ({text.First()})")
            .ToList();

        Assert.True(texts.Count > 1000, $"Only {texts.Count} texts were found. The search is broken.");
        Assert.True(added.Count == 0, $"Add the Chinese word of these texts to {WordsFile}:" + Lines(added));
    }

    [AvaloniaFact]
    public void ExpectedFile_EveryLine_IsStillMissing()
    {
        var missing = Missing(ShownTexts.All(), LanguageChoice.Chinese.Table()).Select(text => text.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var stale = Expected().Where(line => !missing.Contains(line)).ToList();

        Assert.True(stale.Count == 0, $"Remove these lines from {ExpectedFile}, they have a word now or CMiX does not show them:" + Lines(stale));
    }

    private static List<string> MissingIn(string english, string source)
    {
        var table = new TextTable([KeyValuePair.Create("Scale", "缩放")]);
        return Missing([new ShownText(english, source, "Sample.axaml")], table).Select(text => text.Key).ToList();
    }

    [Theory]
    [InlineData("Scale")]
    [InlineData("scale")]
    [InlineData("Scale X")]
    [InlineData("Scale 2")]
    [InlineData("Command|Scale")]
    public void Missing_ATextWithAWordThroughARule_IsNotFound(string english)
    {
        Assert.Empty(MissingIn(english, "label"));
    }

    [Theory]
    [InlineData("Offset", "Offset")]
    [InlineData("Offset X", "Offset X")]
    [InlineData("Scale Mode", "Scale Mode")]
    [InlineData("First\nSecond", "First\\nSecond")]
    [InlineData("BlendMode|Screen", "Screen")]
    public void Missing_ATextWithNoWord_IsFound(string english, string line)
    {
        Assert.Equal([line], MissingIn(english, "label"));
    }

    [Fact]
    public void Missing_ANameThatStaysInEnglish_IsNotFound()
    {
        Assert.Empty(MissingIn("LISA", "label"));
        Assert.Empty(MissingIn("X", "label"));
        Assert.Empty(MissingIn("FilterFormat|Lut", "label"));
        Assert.Empty(MissingIn("Shift", ShownTexts.KeyHint));
        Assert.Equal(["Shift"], MissingIn("Shift", "label"));
        Assert.Equal(["Alt+Drag"], MissingIn("Alt+Drag", ShownTexts.KeyHint));
    }
}
