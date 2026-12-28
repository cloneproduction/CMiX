// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Xml;
using System.Xml.Linq;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// A row that picks one entry of a list is a setting of its own. It shares a line with another row only when the two rows are one choice.
public class StitchedSettingsTests
{
    // The end of the path of a file, and why its rows share a line.
    private static readonly Dictionary<string, string> Allowed = new()
    {
        ["Filters/ConvertColor.axaml"] = "From and To are one choice: the conversion.",
        ["Texturing/SamplerState.axaml"] = "Address U and V are one choice: the address of the texture.",
        ["Tempo/Easing.axaml"] = "Function and Mode are one choice: the curve of the easing.",
    };

    private static string Relative(string file) => SourceTree.Relative(file).Replace('\\', '/');

    private static bool IsVerticalStitchedStack(XElement element) =>
        element.Name.LocalName == "StackPanelPositioned" && (string?)element.Attribute("Orientation") != "Horizontal";

    private static bool IsSetting(XElement element) => element.Name.LocalName is "ListBoxCaptioned" or "ComboBoxEnumValue";

    private static List<(string File, int Line)> Stacks() =>
        SourceTree.AxamlFiles()
            .Where(file => Relative(file).Contains("CMiX.Studio.Avalonia/Views/"))
            .SelectMany(file => XDocument.Load(file, LoadOptions.SetLineInfo).Descendants()
                .Where(element => IsVerticalStitchedStack(element) && element.Descendants().Any(IsSetting))
                .Select(element => (Relative(file), ((IXmlLineInfo)element).LineNumber)))
            .ToList();

    [Fact]
    public void Scan_StitchedSettingsNotInTheList_AreNotFound()
    {
        var wrong = Stacks().Where(stack => !Allowed.Keys.Any(stack.File.EndsWith)).Select(stack => $"{stack.File}:{stack.Line}").ToList();

        Assert.True(wrong.Count == 0, "These rows are different settings. Put them in a StackPanelSections, not in a StackPanelPositioned:"
            + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Allowed_EveryEntry_IsStillInTheFiles()
    {
        var files = Stacks().Select(stack => stack.File).ToList();

        Assert.Empty(Allowed.Keys.Where(entry => !files.Any(file => file.EndsWith(entry))));
    }
}
