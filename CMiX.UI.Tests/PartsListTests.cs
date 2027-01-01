// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using CMiX.UI.Themes;
using Xunit;

namespace CMiX.UI.Tests;

// Each public control of CMiX.UI is in docs/parts.md, or here with the reason why it is not a part.
public class PartsListTests
{
    private static readonly Dictionary<string, string> NotAPart = new()
    {
        ["AreaSplitPreview"] = "PanelAreas shows it",
        ["GridSplitterEdge"] = "PanelAreas shows it",
        ["CheckMark"] = "The toggles show it",
        ["ColorPickerBase"] = "A base class",
        ["ColorPickerSliders"] = "ColorPickerFull shows it",
        ["ColorPickerWheel"] = "ColorPickerFull shows it",
        ["ContentControlNearView"] = "Only ListCardModifier uses it, for the place of a card",
        ["DropdownFrame"] = "The popups draw it",
        ["ListPickerBase"] = "A base class",
        ["NumericInput"] = "The number editors show it",
        ["PopupFrame"] = "The popups and DialogFrame draw it",
        ["PopupSurface"] = "The popups draw it",
        ["PopupTip"] = "The popups draw it",
        ["ToolTipCard"] = "The theme of the tooltip draws it",
        ["UserControlCaptioned"] = "A base class",
    };

    private static readonly Regex Span = new("`([^`\r\n]+)`");
    private static readonly Regex Word = new(@"\w+");

    private static string ThisFile([CallerFilePath] string path = "") => path;

    private static HashSet<string> NamesOfTheList()
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, ".."));
        var document = File.ReadAllText(Path.Combine(root, "docs", "parts.md"));
        var end = document.IndexOf("## Candidates", StringComparison.Ordinal);
        Assert.True(end > 0, "docs/parts.md has no section \"## Candidates\". The check is broken.");

        return Span.Matches(document[..end])
            .SelectMany(span => Word.Matches(span.Groups[1].Value))
            .Select(word => word.Value)
            .ToHashSet();
    }

    private static HashSet<string> ControlsOfTheLibrary()
    {
        var controls = typeof(CMiXTheme).Assembly.GetExportedTypes()
            .Where(type => type.IsClass && !type.IsAbstract && type.IsAssignableTo(typeof(Control)))
            .Select(type => type.Name.Split('`')[0])
            .ToHashSet();
        Assert.True(controls.Count > 0, "The scan found no control. The scan is broken.");

        return controls;
    }

    [Fact]
    public void Controls_OfTheLibrary_AreInTheListOrNotAPart()
    {
        var names = NamesOfTheList();

        var missing = ControlsOfTheLibrary()
            .Where(control => !names.Contains(control) && !NotAPart.ContainsKey(control))
            .Order()
            .ToList();

        Assert.True(missing.Count == 0,
            "Add a row to docs/parts.md, or a line to NotAPart with its reason: " + string.Join(", ", missing));
    }

    [Fact]
    public void NotAPart_EachEntry_IsAControlThatTheListDoesNotName()
    {
        var names = NamesOfTheList();
        var controls = ControlsOfTheLibrary();

        var wrong = NotAPart.Keys.Where(entry => !controls.Contains(entry) || names.Contains(entry)).Order().ToList();

        Assert.True(wrong.Count == 0,
            "Remove from NotAPart what is no control, or what docs/parts.md names: " + string.Join(", ", wrong));
    }
}
