// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;
using System.Xml.Linq;
using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Language;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Language;

// Each word of the file is the word of a text that CMiX shows.
public class StaleWordTests
{
    private static readonly Regex Mark = new(@"⟦(\d+)⟧", RegexOptions.Compiled);

    private static List<string> KeysOf(string wordsFile) =>
        XDocument.Load(Path.Combine(SourceTree.Root(), wordsFile)).Root!.Elements("data")
            .Select(data => data.Attribute("name")!.Value)
            .ToList();

    // Each key gets its number as its word, so the table itself says which key gives the word of a text.
    private static List<string> Stale(List<string> keys, IEnumerable<string> texts)
    {
        var table = new TextTable(keys.Select((key, number) => KeyValuePair.Create(key, $"⟦{number}⟧")));
        var used = texts
            .Select(text => Mark.Match(table.Of(text)))
            .Where(mark => mark.Success)
            .Select(mark => int.Parse(mark.Groups[1].Value))
            .ToHashSet();
        return keys.Where((_, number) => !used.Contains(number)).ToList();
    }

    [AvaloniaTheory]
    [InlineData("CMiX.Studio.Avalonia/Language/Texts.zh-Hans.resx")]
    [InlineData("CMiX.Studio.Avalonia/Language/Texts.tr.resx")]
    public void Words_EveryKeyOfAFile_IsATextOfCMiX(string wordsFile)
    {
        var keys = KeysOf(wordsFile);

        var stale = Stale(keys, ShownTexts.All().Select(text => text.English));

        Assert.True(keys.Count > 0, "No key was found. The scan is broken.");
        Assert.True(stale.Count == 0, $"Remove these keys from {wordsFile}, or add their source to ShownTexts:"
            + Environment.NewLine + string.Join(Environment.NewLine, stale));
    }

    [Fact]
    public void Stale_AKeyThatATextUsesThroughARule_IsNotFound()
    {
        Assert.Empty(Stale(["Scale", "Add", "Screen"], ["Scale X", "Command|Add", "screen"]));
    }

    [Fact]
    public void Stale_AKeyThatNoTextUses_IsFound()
    {
        Assert.Equal(["Offset"], Stale(["Scale", "Offset"], ["Scale X"]));
        Assert.Equal(["Scale"], Stale(["Scale", "Scale X"], ["Scale X"]));
    }
}
