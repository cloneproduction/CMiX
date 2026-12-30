// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// Each name in backticks in ARCHITECTURE.md and in docs/parts.md exists in the code. A span with a placeholder, as <Name>Model.cs, is not a name.
public class ArchitectureNamesTests
{
    private static readonly Regex Span = new("`([^`\r\n]+)`");
    private static readonly Regex Placeholder = new("<(Name|Area)>");
    private static readonly Regex Name = new(@"\b[A-Z]\w*[a-z]\w*");
    private static readonly Regex Word = new(@"\w+");
    private static readonly Regex LineComment = new(@"//[^\n]*");

    private static IEnumerable<string> NamesIn(string text) =>
        Span.Matches(text)
            .Select(match => match.Groups[1].Value)
            .Where(span => !Placeholder.IsMatch(span))
            .SelectMany(span => Name.Matches(span).Select(match => match.Value))
            .Distinct();

    // The words of the C# code without its comments, the names of the files and the names of the folders.
    private static HashSet<string> WordsOfTheCode()
    {
        var words = new HashSet<string>();
        foreach (var file in SourceTree.CSharpFilesWithTests())
        {
            words.UnionWith(WordsOf(SourceTree.Relative(file)));
            words.UnionWith(WordsOf(LineComment.Replace(File.ReadAllText(file), "")));
        }

        foreach (var folder in Directory.EnumerateDirectories(SourceTree.Root()))
            words.UnionWith(WordsOf(Path.GetFileName(folder)));

        return words;
    }

    private static IEnumerable<string> WordsOf(string text) => Word.Matches(text).Select(match => match.Value);

    [Theory]
    [InlineData("ARCHITECTURE.md")]
    [InlineData("docs/parts.md")]
    public void Names_OfTheDocument_ExistInTheCode(string path)
    {
        var document = File.ReadAllText(Path.Combine(SourceTree.Root(), path));
        var words = WordsOfTheCode();

        var missing = NamesIn(document).Where(name => !words.Contains(name)).ToList();

        Assert.True(missing.Count == 0, path + " names what the code does not have: " + string.Join(", ", missing));
    }

    [Theory]
    [InlineData("`GenericValue<T>` is one value", "GenericValue")]
    [InlineData("`ManagerData.SelectedItem`", "ManagerData SelectedItem")]
    [InlineData("`<Name>Model.cs`", "")]
    [InlineData("A Service with no backticks", "")]
    public void NamesIn_AText_GivesTheNamesInBackticks(string text, string expected)
    {
        Assert.Equal(expected, string.Join(" ", NamesIn(text)));
    }
}
