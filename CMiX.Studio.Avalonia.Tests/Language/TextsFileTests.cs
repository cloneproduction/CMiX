// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;
using System.Xml.Linq;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Language;

// The rules of a file of words. The build gives no error for a fault in it.
public class TextsFileTests
{
    private static readonly Regex Place = new(@"\{(\d+)", RegexOptions.Compiled);

    private static string FileText(string file) =>
        File.ReadAllText(Path.Combine(SourceTree.Root(), "CMiX.Studio.Avalonia", "Language", file));

    private static List<(string Key, string Word)> Read(string resx) =>
        XDocument.Parse(resx, LoadOptions.PreserveWhitespace).Root!.Elements("data")
            .Select(data => (data.Attribute("name")!.Value, data.Element("value")?.Value ?? ""))
            .ToList();

    private static List<string> Faults(string resx)
    {
        var entries = Read(resx);
        return entries.SelectMany(entry => FaultsOf(entry.Key, entry.Word))
            .Concat(DoubleKeys(entries))
            .Concat(KeysOutOfOrder(entries))
            .ToList();
    }

    private static IEnumerable<string> FaultsOf(string key, string word)
    {
        if (string.IsNullOrWhiteSpace(word))
        {
            yield return $"empty word: {key}";
            yield break;
        }

        if (!Places(key).SetEquals(Places(word)))
            yield return $"other places: {key}";

        if (key.Count(IsLineBreak) != word.Count(IsLineBreak))
            yield return $"other line breaks: {key}";

        if (HasNewSpace(key[0], word[0]) || HasNewSpace(key[^1], word[^1]))
            yield return $"space at an end: {key}";
    }

    private static IEnumerable<string> DoubleKeys(List<(string Key, string Word)> entries) =>
        entries.GroupBy(entry => entry.Key, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => $"double key: {group.Key}");

    private static IEnumerable<string> KeysOutOfOrder(List<(string Key, string Word)> entries) =>
        entries.Zip(entries.Skip(1))
            .Where(pair => StringComparer.OrdinalIgnoreCase.Compare(pair.First.Key, pair.Second.Key) > 0)
            .Select(pair => $"out of order: {pair.Second.Key}");

    private static HashSet<int> Places(string text) =>
        Place.Matches(text).Select(match => int.Parse(match.Groups[1].Value)).ToHashSet();

    private static bool IsLineBreak(char letter) => letter == '\n';

    private static bool HasNewSpace(char inKey, char inWord) => char.IsWhiteSpace(inWord) && !char.IsWhiteSpace(inKey);

    // A sample file. Each entry is a key and its word, as XML text.
    private static string Resx(params string[] keysAndWords) =>
        "<root>" + string.Concat(keysAndWords.Chunk(2).Select(entry =>
            $"""<data name="{entry[0]}" xml:space="preserve"><value>{entry[1]}</value></data>""")) + "</root>";

    [Theory]
    [InlineData("Texts.zh-Hans.resx")]
    [InlineData("Texts.tr.resx")]
    public void Faults_OfAFileOfTheStudio_AreNone(string file)
    {
        var text = FileText(file);
        var faults = Faults(text);

        Assert.True(Read(text).Count > 0, "No word was found. The scan is broken.");
        Assert.True(faults.Count == 0, $"Correct these words of {file}:"
            + Environment.NewLine + string.Join(Environment.NewLine, faults));
    }

    [Theory]
    [InlineData("Clock source: {0}", "时钟源：{0}")]
    [InlineData("{0} of {1}", "{1} 中的 {0}")]
    [InlineData("First&#10;Second", "第一\n第二")]
    [InlineData("Save as ", "另存为 ")]
    [InlineData("Save as ", "另存为")]
    public void Faults_GoodWord_AreNone(string key, string word)
    {
        Assert.Empty(Faults(Resx(key, word)));
    }

    [Theory]
    [InlineData("Play", "", "empty word: Play")]
    [InlineData("Play", " ", "empty word: Play")]
    [InlineData("Clock source: {0}", "时钟源", "other places: Clock source: {0}")]
    [InlineData("{0} of {1}", "{0} {2}", "other places: {0} of {1}")]
    [InlineData("Offset {0}", "偏移 {0} {1}", "other places: Offset {0}")]
    [InlineData("First&#10;Second", "第一第二", "other line breaks: First\nSecond")]
    [InlineData("Play", "播\n放", "other line breaks: Play")]
    [InlineData("Play", " 播放", "space at an end: Play")]
    [InlineData("Play", "播放 ", "space at an end: Play")]
    public void Faults_BadWord_AreFound(string key, string word, string fault)
    {
        Assert.Equal([fault], Faults(Resx(key, word)));
    }

    [Theory]
    [InlineData("Move up", "Move Up")]
    [InlineData("Move up", "Move up")]
    public void Faults_KeysThatDifferOnlyByCase_AreFound(string first, string second)
    {
        Assert.Equal(["double key: Move up"], Faults(Resx(first, "上移", second, "上移")));
    }

    [Fact]
    public void Faults_KeyOutOfOrder_IsFound()
    {
        Assert.Empty(Faults(Resx("add", "添加", "Blur", "模糊", "copy", "复制")));
        Assert.Equal(["out of order: Blur"], Faults(Resx("copy", "复制", "Blur", "模糊", "Play", "播放")));
    }
}
