// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Security;
using System.Xml.Linq;
using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Language;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Language;

// Each English text of CMiX has a word in each other language, or it is a name that stays in English.
public class MissingWordTests
{
    // A word can be the same as in English: Tempo is Tempo in Turkish. So each key gets a word that no text has.
    private static TextTable KeysOf(string wordsFile) =>
        new(XDocument.Load(Path.Combine(SourceTree.Root(), wordsFile)).Root!.Elements("data")
            .Select(data => KeyValuePair.Create(data.Attribute("name")!.Value, "⟦word⟧")));

    // The line of the file of words, with an empty place for the word.
    private static string LineToAdd(string text) =>
        $"""<data name="{SecurityElement.Escape(text).ReplaceLineEndings("&#xA;")}" xml:space="preserve"><value></value></data>""";

    // The table gives a text with no word back in English, with no context.
    private static bool IsMissing(ShownText text, TextTable table) =>
        !StaysInEnglish(text) && table.Of(text.English) == text.OnScreen;

    // Shift is the name of a key in a key hint, and a word of CMiX everywhere else.
    private static bool StaysInEnglish(ShownText text) =>
        NamesInEnglish.Contains(text.OnScreen) || (text.Source == ShownTexts.KeyHint && NamesInEnglish.IsGesture(text.OnScreen));

    // Upper and lower case are the same word. A text has no context here: BlendMode|Screen is Screen.
    private static List<IGrouping<string, ShownText>> Missing(IEnumerable<ShownText> texts, TextTable table) =>
        texts.Where(text => IsMissing(text, table))
            .GroupBy(text => text.OnScreen, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();

    [AvaloniaTheory]
    [InlineData("CMiX.Studio.Avalonia/Language/Texts.zh-Hans.resx")]
    [InlineData("CMiX.Studio.Avalonia/Language/Texts.tr.resx")]
    public void Words_EveryTextOfCMiX_HasAWord(string wordsFile)
    {
        var texts = ShownTexts.All();

        var missing = Missing(texts, KeysOf(wordsFile))
            .Select(text => $"{LineToAdd(text.Key)}    ({text.First()})")
            .ToList();

        Assert.True(texts.Count > 1000, $"Only {texts.Count} texts were found. The search is broken.");
        Assert.True(missing.Count == 0, $"Add these lines to {wordsFile} in the order of the names, with the word in <value>. "
            + "A name that stays in English goes to NamesInEnglish, with its reason:"
            + Environment.NewLine + string.Join(Environment.NewLine, missing));
    }

    [Theory]
    [InlineData("Offset", "Offset")]
    [InlineData("Save & \"Load\"", "Save &amp; &quot;Load&quot;")]
    [InlineData("First\nSecond", "First&#xA;Second")]
    public void LineToAdd_AText_IsALineOfTheFileOfWords(string english, string name)
    {
        Assert.Equal($"<data name=\"{name}\" xml:space=\"preserve\"><value></value></data>", LineToAdd(english));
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
    [InlineData("First\nSecond", "First\nSecond")]
    [InlineData("BlendMode|Screen", "Screen")]
    public void Missing_ATextWithNoWord_IsFound(string english, string text)
    {
        Assert.Equal([text], MissingIn(english, "label"));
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
