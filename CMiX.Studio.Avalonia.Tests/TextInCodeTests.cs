// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;
using System.Xml.Linq;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// A string of the code that looks like a text for a person is a key of the words, or it is in Allowed with the reason.
// A text looks so with two words, with one word in a property that shows, or with a value between its letters: $"Output {number}".
public class TextInCodeTests
{
    private static readonly string[] Projects = ["CMiX.Studio.Avalonia/", "CMiX.UI/"];

    // A comment, a character or a string. A comment and a character come first, so a quote inside them starts no string.
    private static readonly Regex Token = new(
        @"(?<skip>//[^\r\n]*|/\*.*?\*/|'(?:[^'\\]|\\.)+')|(?<string>\$*""""""(?<raw>.*?)""""""|(?:\$@|@\$|@)""(?<verbatim>(?:[^""]|"""")*)""|\$?""(?<plain>(?:[^""\\\r\n]|\\.)*)"")",
        RegexOptions.Compiled | RegexOptions.Singleline);

    private static readonly Regex Place = new(@"\{[^}]*\}", RegexOptions.Compiled);
    private static readonly Regex TwoWords = new(@"\p{L}{2,}[,.:]?\s+\(?\p{L}", RegexOptions.Compiled);
    private static readonly Regex OneWord = new(@"\p{L}{2,}", RegexOptions.Compiled);

    // The code before a string that shows: Header = "...", string Title => "...", SetTip(control, "...").
    private static readonly Regex ShowsNext = new(
        @"(?:\b\w*(?:Header|Text|Content|Tip|Title|Watermark|Caption|Label|Description|Reason)\s*(?:=|=>)|\b(?:SetTip|SetText)\([^;]*,|\bnew TipContent\()\s*$",
        RegexOptions.Compiled);

    private static readonly Regex ForADeveloper = new(@"\w*Exception\(|\bDebug\.|\bTrace\.|\bnameof\($|\bconst string \w*Shader = $", RegexOptions.Compiled);

    // The file, the string, and why it is no key of the words.
    private static readonly (string File, string Text, string Reason)[] Allowed =
    [
        ("CMiX.Studio.Avalonia/Language/LanguageWatcher.cs", "The words of the language {choice.Name} are missing. The Studio shows English.", "it shows only when the words are missing"),
        ("CMiX.Studio.Avalonia/Preview/PreviewReceiver.cs", "CMiX Preview", "the name of a Spout sender"),
        ("CMiX.Studio.Avalonia/Preview/PreviewSource.cs", "CMiX Output {Output}", "the name of a Spout sender"),
        ("CMiX.Studio.Avalonia/Preview/PreviewSource.cs", "Output {Output}", "the layout saves it, and no view shows it"),
        ("CMiX.Studio.Avalonia/Shell/Networking/NetworkStatus.cs", "{MillisecondsOf(answer)} ms", "the sign of a unit"),
        ("CMiX.Studio.Avalonia/Shell/Settings/Shortcuts/KeyboardLayout.cs", "Alt Gr", "the name that is printed on the key"),
        ("CMiX.Studio.Avalonia/Shell/Themes/StudioFonts.cs", "Microsoft YaHei UI, Microsoft YaHei", "the name of a font"),
        ("CMiX.Studio.Avalonia/Shell/Themes/StudioFonts.cs", "U+2E80-303F, U+3400-9FFF, U+F900-FAFF, U+FF00-FFEF", "the letters that a font gives"),
        ("CMiX.Studio.Avalonia/Views/Shell/Dialogs/DialogMessage.axaml.cs", "{item.Result}Button", "the name of a control"),
        ("CMiX.Studio.Avalonia/Views/Texturing/SelectorTexture.axaml.cs", "Add {role}", "a caption: the control translates it, and ShownTexts reads it for each role"),
    ];

    private static readonly Lazy<HashSet<string>> Keys = new(() =>
    {
        var file = Path.Combine(SourceTree.Root(), "CMiX.Studio.Avalonia", "Language", "Texts.zh-Hans.resx");
        var keys = XDocument.Load(file).Root!.Elements("data").Select(data => data.Attribute("name")!.Value).ToList();
        // KeyHint|move point is the word of the string "move point".
        return keys.Concat(keys.Select(key => key[(key.IndexOf('|') + 1)..])).ToHashSet(StringComparer.OrdinalIgnoreCase);
    });

    private static List<(string File, int Line, string Text)> Found() =>
        SourceTree.CSharpFiles()
            .Select(path => (Path: path, File: SourceTree.Relative(path).Replace('\\', '/')))
            .Where(file => Projects.Any(project => file.File.StartsWith(project, StringComparison.Ordinal)))
            .SelectMany(file => TextsIn(File.ReadAllText(file.Path)).Select(text => (file.File, text.Line, text.Text)))
            .ToList();

    private static IEnumerable<(int Line, string Text)> TextsIn(string code)
    {
        foreach (Match token in Token.Matches(code))
        {
            if (!token.Groups["string"].Success)
                continue;

            var before = StatementBefore(code, token.Index);
            var text = token.Groups["raw"].Value + token.Groups["verbatim"].Value + token.Groups["plain"].Value;
            if (!ForADeveloper.IsMatch(before) && LooksLikeAText(text, token.Value.StartsWith('$'), before))
                yield return (code.AsSpan(0, token.Index).Count('\n') + 1, text);
        }
    }

    // The code from the start of the statement to the string.
    private static string StatementBefore(string code, int index)
    {
        var start = code.LastIndexOfAny([';', '{', '}'], Math.Max(index - 1, 0)) + 1;
        return code[start..index];
    }

    private static bool LooksLikeAText(string text, bool hasPlaces, string before)
    {
        if (!hasPlaces)
            return TwoWords.IsMatch(text) || OneWord.IsMatch(text) && ShowsNext.IsMatch(before);

        return OneWord.IsMatch(Place.Replace(text, ""));
    }

    private static bool IsKey(string text) => Keys.Value.Contains(Regex.Unescape(text));

    [Fact]
    public void Scan_ATextWithNoWord_IsNotFound()
    {
        var found = Found();
        var wrong = found
            .Where(use => !Allowed.Any(entry => entry.File == use.File && entry.Text == use.Text) && !IsKey(use.Text))
            .Select(use => $"{use.File}:{use.Line} \"{use.Text}\"")
            .ToList();

        Assert.True(found.Count > 100, "Too few texts were found. The scan is broken.");
        Assert.True(wrong.Count == 0, "Write these texts with UiText.Of or UiText.Format, with their word in Texts.zh-Hans.resx, or add them to Allowed with the reason:"
            + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Allowed_EveryEntry_StillFindsAText()
    {
        var found = Found();
        var stale = Allowed
            .Where(entry => !found.Any(use => use.File == entry.File && use.Text == entry.Text) || IsKey(entry.Text))
            .Select(entry => $"{entry.Text} in {entry.File}")
            .ToList();

        Assert.True(stale.Count == 0, "Take these lines out of Allowed, they find no text:" + Environment.NewLine + string.Join(Environment.NewLine, stale));
    }

    [Theory]
    [InlineData("""log.Info("No sender here");""", "No sender here")]
    [InlineData("""log.Info($"Output {number}");""", "Output {number}")]
    [InlineData("""button.Header = "Channels";""", "Channels")]
    [InlineData("""public string Title => "Channels";""", "Channels")]
    [InlineData("""ToolTip.SetTip(button, "Channels");""", "Channels")]
    [InlineData("""var tip = new TipContent("Channels", null);""", "Channels")]
    [InlineData("""var mark = '"'; log.Info("No sender here");""", "No sender here")]
    public void TextsIn_ATextForAPerson_IsFound(string code, string text)
    {
        Assert.Equal([text], TextsIn(code).Select(found => found.Text));
    }

    [Theory]
    [InlineData("""// log.Info("No sender here");""")]
    [InlineData("""throw new ArgumentException("The sender is wrong.");""")]
    [InlineData("""Debug.WriteLine($"The drop failed. {error}");""")]
    [InlineData("""private const string ChannelShader = "return float4(value, 1);";""")]
    [InlineData("""button.IconKey = "Channels";""")]
    [InlineData("""var text = $"{first}: {second}";""")]
    public void TextsIn_AnotherString_IsNotFound(string code)
    {
        Assert.Empty(TextsIn(code));
    }
}
