// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// A text of a view starts at the left edge of its box. A format that starts with a name is written '{}{0} X'.
public class LeadingSpaceTests
{
    private static readonly Regex Comment = new("<!--.*?-->", RegexOptions.Singleline | RegexOptions.Compiled);
    private static readonly Regex Format = new(@"\bStringFormat\s*=\s*(['""])(?:\{\})?(?<text>.*?)\1", RegexOptions.Singleline | RegexOptions.Compiled);
    private static readonly Regex Text = new(@"\b(?:Caption|Text|Content|Header|Watermark|ToolTip\.Tip)\s*=\s*""(?<text>[^""]*)""", RegexOptions.Compiled);

    [Fact]
    public void Text_OfAView_StartsWithNoSpace()
    {
        var all = SourceTree.AxamlFiles().SelectMany(Texts).ToList();
        var wrong = all.Where(t => t.Text.StartsWith(' ')).Select(t => $"{t.Source} in {t.File}").ToList();

        Assert.True(all.Count > 0, "The scan found no text. The scan is broken.");
        Assert.True(wrong.Count == 0,
            "Remove the space at the start of the text:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    private static IEnumerable<(string File, string Source, string Text)> Texts(string file)
    {
        var content = Comment.Replace(File.ReadAllText(file), string.Empty);
        return Format.Matches(content).Concat(Text.Matches(content))
            .Select(match => (SourceTree.Relative(file), match.Value, match.Groups["text"].Value));
    }
}
