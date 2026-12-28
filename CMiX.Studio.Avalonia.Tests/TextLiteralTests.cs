// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// A text that a view writes goes through the table of words: Header="{ui:Text Channels}" and not Header="Channels".
// A Caption is not checked: the control translates it where it draws it.
public class TextLiteralTests
{
    private static readonly string[] TextAttributes =
    [
        "Header", "Text", "Content", "Tip", "ToolTip.Tip", "ToolTipText", "Title", "DisabledReason", "Watermark", "PlaceholderText",
        "PopupTitle.Text", "ControlTitle.Text",
    ];

    // The sentence of a binding: StringFormat='Clock source: {0}'. A format with no place, as F2, is a format of a number.
    private static readonly Regex Sentence = new(@"StringFormat\s*=\s*(?:'([^']*\{[^']*)'|([^',]*\{[^',]*))", RegexOptions.Compiled);
    private static readonly Regex Place = new(@"\{[^}]*\}", RegexOptions.Compiled);

    // A file, the text, and why it stays in English.
    private static readonly (string File, string Text, string Reason)[] Allowed =
    [
        ("CMiX.Studio.Avalonia/Views/Shell/Windows/MainWindow.axaml", "CMiX", "the name of the product"),
        ("CMiX.Studio.Avalonia/Views/Texturing/Filters/ColorCurves.axaml", "M", "the letter of a color channel"),
        ("CMiX.Studio.Avalonia/Views/Texturing/Filters/ColorCurves.axaml", "R", "the letter of a color channel"),
        ("CMiX.Studio.Avalonia/Views/Texturing/Filters/ColorCurves.axaml", "G", "the letter of a color channel"),
        ("CMiX.Studio.Avalonia/Views/Texturing/Filters/ColorCurves.axaml", "B", "the letter of a color channel"),
        ("CMiX.Studio.Avalonia/Views/Texturing/Filters/ColorCurves.axaml", "A", "the letter of a color channel"),
        ("CMiX.UI/Controls/ColorPicker/ColorPickerSliders.axaml", "HSV", "the name of a format"),
        ("CMiX.UI/Controls/ColorPicker/ColorPickerSliders.axaml", "RGB", "the name of a format"),
        ("CMiX.UI/Controls/Vectors/SelectorAxis3.axaml", "X", "an axis letter"),
        ("CMiX.UI/Controls/Vectors/SelectorAxis3.axaml", "Y", "an axis letter"),
        ("CMiX.UI/Controls/Vectors/SelectorAxis3.axaml", "Z", "an axis letter"),
    ];

    // A file, or a folder that ends with a slash, and the step of docs/plans/chinese-ui-plan.md that translates it.
    private static readonly (string Place, string Step)[] NotYet =
    [
        ("CMiX.Studio.Avalonia/Views/Shell/Areas/", "2.5"),
        ("CMiX.Studio.Avalonia/Views/Shell/Dialogs/DialogAbout.axaml", "2.5"),
        ("CMiX.Studio.Avalonia/Views/Shell/Dialogs/DialogError.axaml", "2.5"),
        ("CMiX.Studio.Avalonia/Views/Shell/Logs/", "2.5"),
        ("CMiX.Studio.Avalonia/Views/Shell/Menus/", "2.5"),
        ("CMiX.Studio.Avalonia/Views/Shell/Networking/PanelSync.axaml", "2.5"),
        ("CMiX.Studio.Avalonia/Views/Shell/Networking/SettingsSync.axaml", "2.5"),
        ("CMiX.Studio.Avalonia/Views/Shell/Windows/WindowLog.axaml", "2.5"),
        ("CMiX.Studio.Avalonia/Views/Tempo/", "2.5"),
        ("CMiX.Studio.Avalonia/Views/Assets/", "2.6"),
        ("CMiX.Studio.Avalonia/Views/Compositing/", "2.6"),
        ("CMiX.Studio.Avalonia/Views/Curves/", "2.6"),
        ("CMiX.Studio.Avalonia/Views/Entities/", "2.6"),
        ("CMiX.Studio.Avalonia/Views/Modulation/", "2.6"),
        ("CMiX.Studio.Avalonia/Views/Rendering/", "2.6"),
        ("CMiX.Studio.Avalonia/Views/Text/", "2.6"),
        ("CMiX.Studio.Avalonia/Views/Tree/", "2.6"),
        ("CMiX.UI/Controls/Collection/", "2.6"),
        ("CMiX.UI/Themes/", "2.6"),
    ];

    private static IEnumerable<(string File, int Line, string Attribute, string Text)> Literals() =>
        SourceTree.AxamlFiles().SelectMany(path => LiteralsIn(File.ReadAllText(path))
            .Select(literal => (SourceTree.Relative(path).Replace('\\', '/'), literal.Line, literal.Attribute, literal.Text)));

    private static IEnumerable<(int Line, string Attribute, string Text)> LiteralsIn(string axaml)
    {
        foreach (var element in XDocument.Parse(axaml, LoadOptions.SetLineInfo).Descendants())
        {
            foreach (var attribute in element.Attributes())
            {
                var name = NameOf(element, attribute);
                if (TextAttributes.Contains(name) && WrittenTextOf(attribute.Value) is { } text && text.Any(char.IsLetter))
                    yield return (((IXmlLineInfo)attribute).LineNumber, name, text);
            }
        }
    }

    // The attribute, or the property of a setter, with no prefix and no brackets: (ui:PopupTitle.Text) gives PopupTitle.Text.
    private static string NameOf(XElement element, XAttribute attribute)
    {
        if (element.Name.LocalName != "Setter")
            return attribute.Name.LocalName;

        if (attribute.Name.LocalName != "Value")
            return "";

        var property = element.Attribute("Property")?.Value.Trim('(', ')') ?? "";
        return property[(property.LastIndexOfAny([':', '|']) + 1)..];
    }

    // The text that the view writes by itself. Null for a binding with no sentence and for a text of {ui:Text}.
    private static string? WrittenTextOf(string value)
    {
        if (!value.StartsWith('{'))
            return value;

        if (value.StartsWith("{ui:Text ", StringComparison.Ordinal))
            return null;

        var sentence = Sentence.Match(value);
        if (!sentence.Success)
            return null;

        return Place.Replace(sentence.Groups[1].Value + sentence.Groups[2].Value, "");
    }

    private static bool Covers(string place, string file)
    {
        if (place.EndsWith('/'))
            return file.StartsWith(place, StringComparison.Ordinal);

        return file == place;
    }

    [Fact]
    public void Scan_AWrittenTextOutsideTheLists_IsNotFound()
    {
        var all = Literals().ToList();
        var wrong = all
            .Where(literal => !Allowed.Any(entry => entry.File == literal.File && entry.Text == literal.Text))
            .Where(literal => !NotYet.Any(entry => Covers(entry.Place, literal.File)))
            .Select(literal => $"{literal.File}:{literal.Line} {literal.Attribute}=\"{literal.Text}\"")
            .ToList();

        Assert.True(wrong.Count == 0, "Write these texts as {ui:Text ...}, with their Chinese word in CMiX.Studio.Avalonia/Language/Texts.zh-Hans.resx:"
            + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Lists_EveryEntry_StillFindsAText()
    {
        var all = Literals().ToList();
        var stale = Allowed
            .Where(entry => !all.Any(literal => literal.File == entry.File && literal.Text == entry.Text))
            .Select(entry => $"Allowed: {entry.Text} in {entry.File}")
            .Concat(NotYet
                .Where(entry => !all.Any(literal => Covers(entry.Place, literal.File)))
                .Select(entry => $"NotYet: {entry.Place}"))
            .ToList();

        Assert.True(stale.Count == 0, "Take these lines out of the lists, they find no text:" + Environment.NewLine + string.Join(Environment.NewLine, stale));
    }

    private static List<string> TextsIn(string element) =>
        LiteralsIn($"""<Panel xmlns="https://github.com/avaloniaui" xmlns:ui="https://github.com/cloneproduction/CMiX.UI">{element}</Panel>""")
            .Select(literal => literal.Text)
            .ToList();

    [Theory]
    [InlineData("""<Expander Header="Channels" />""")]
    [InlineData("""<TextBlock Text="Channels" />""")]
    [InlineData("""<Button Content="Channels" />""")]
    [InlineData("""<ui:ButtonIcon Tip="Channels" />""")]
    [InlineData("""<Button ToolTip.Tip="Channels" />""")]
    [InlineData("""<ui:TextBlockTrimmed ToolTipText="Channels" />""")]
    [InlineData("""<Window Title="Channels" />""")]
    [InlineData("""<ui:ButtonIcon DisabledReason="Channels" />""")]
    [InlineData("""<TextBox Watermark="Channels" />""")]
    [InlineData("""<TextBox PlaceholderText="Channels" />""")]
    [InlineData("""<Button ui:PopupTitle.Text="Channels" />""")]
    [InlineData("""<Button ui:ControlTitle.Text="Channels" />""")]
    [InlineData("""<Setter Property="Header" Value="Channels" />""")]
    [InlineData("""<Setter Property="ToolTip.Tip" Value="Channels" />""")]
    [InlineData("""<Setter Property="(ui:PopupTitle.Text)" Value="Channels" />""")]
    [InlineData("""<Setter Property="(ui|ControlTitle.Text)" Value="Channels" />""")]
    [InlineData("""<TextBlock Text="{Binding Name, StringFormat='Channels{0}'}" />""")]
    [InlineData("""<TextBlock Text="{Binding Name, StringFormat='{}{0}Channels'}" />""")]
    public void LiteralsIn_AWrittenText_IsFound(string element)
    {
        Assert.Equal(["Channels"], TextsIn(element));
    }

    [Theory]
    [InlineData("""<Expander Header="{ui:Text Channels}" />""")]
    [InlineData("""<Button ToolTip.Tip="{ui:Text 'Add a channel'}" />""")]
    [InlineData("""<Button ui:PopupTitle.Text="{ui:Text {Binding Caption, StringFormat='{}{0} Y'}}" />""")]
    [InlineData("""<TextBlock Text="{Binding Name}" />""")]
    [InlineData("""<TextBlock Text="{Binding Bpm, StringFormat=F2}" />""")]
    [InlineData("""<TextBlock Text="{Binding Bpm, StringFormat={}{0:N3}}" />""")]
    [InlineData("""<TextBlock Text="+ 1" />""")]
    [InlineData("""<ui:DragValue Caption="Channels" />""")]
    [InlineData("""<Setter Property="Background" Value="Transparent" />""")]
    [InlineData("""<!-- <Expander Header="Channels" /> -->""")]
    public void LiteralsIn_NoWrittenText_IsNotFound(string element)
    {
        Assert.Empty(TextsIn(element));
    }
}
