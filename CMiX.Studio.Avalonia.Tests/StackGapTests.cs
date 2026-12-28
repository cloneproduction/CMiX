// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Xml;
using System.Xml.Linq;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// The rows and the sections of a view are in a StackPanelSections: it knows the gap of each pair. A plain StackPanel does not.
public class StackGapTests
{
    // The end of the path of a file, and why its plain stacks stay.
    private static readonly Dictionary<string, string> Allowed = new()
    {
        ["Compositing/PanelComposable.axaml"] = "The settings box has a padding of its own, so it gives the gap below it.",
        ["Entities/FullscreenQuad.axaml"] = "The color row has a padding of its own, so it gives the gap below it.",
        ["Entities/PanelEntity.axaml"] = "The color row has a padding of its own, so it gives the gap below it.",
        ["Networking/PanelSync.axaml"] = "The settings have a padding of their own, so they give the gap below them.",
        ["Modulation/SectionEntityModifiers.axaml"] = "The content of an add popup. It shows one of its two parts.",
        ["Presets/SelectorPreset.axaml"] = "The entries of a popup are SpacingItem apart.",
        ["Areas/PanelSide.axaml"] = "The entries of a popup are SpacingItem apart.",
        ["Tree/PanelProjectTree.axaml"] = "The tree, its search message and the room under it touch on purpose.",
        ["Tempo/PanelTempo.axaml"] = "It is a container that measures its width, and it has no sections.",
        ["Dialogs/DialogFrame.axaml"] = "The text and the buttons of a dialog are two groups, so they are SpacingMD apart.",
    };

    private static string Relative(string file) => SourceTree.Relative(file).Replace('\\', '/');

    private static bool IsPlainVerticalStack(XElement element) =>
        element.Name.LocalName == "StackPanel"
        && (string?)element.Attribute("Orientation") != "Horizontal"
        && element.Elements().Count(child => !child.Name.LocalName.Contains('.')) > 1;

    private static bool IsSectionsWithAGap(XElement element) =>
        element.Name.LocalName == "StackPanelSections" && element.Attribute("Spacing") is not null;

    private static List<(string File, int Line)> Stacks() =>
        SourceTree.AxamlFiles()
            .Where(file => Relative(file).Contains("CMiX.Studio.Avalonia/Views/"))
            .SelectMany(file => XDocument.Load(file, LoadOptions.SetLineInfo).Descendants()
                .Where(element => IsPlainVerticalStack(element) || IsSectionsWithAGap(element))
                .Select(element => (Relative(file), ((IXmlLineInfo)element).LineNumber)))
            .ToList();

    [Fact]
    public void Scan_PlainStacksNotInTheList_AreNotFound()
    {
        var wrong = Stacks().Where(stack => !Allowed.Keys.Any(stack.File.EndsWith)).Select(stack => $"{stack.File}:{stack.Line}").ToList();

        Assert.True(wrong.Count == 0, "Use a StackPanelSections with no Spacing here:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void Allowed_EveryEntry_IsStillInTheFiles()
    {
        var files = Stacks().Select(stack => stack.File).ToList();

        Assert.Empty(Allowed.Keys.Where(entry => !files.Any(file => file.EndsWith(entry))));
    }
}
