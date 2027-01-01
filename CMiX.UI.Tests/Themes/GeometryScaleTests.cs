// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Headless.XUnit;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes;

// Every size and every space of Geometry.axaml is a step of the scale, or a sum of tokens that this test names.
// A line (an outline, a separator, a stroke) is not a space and is not checked.
public class GeometryScaleTests
{
    private static readonly double[] Steps = [0, 1, 2, 4, 8, 16, 24];

    // A big control can take 32. Each key needs a reason.
    private static readonly Dictionary<string, string> Big = new()
    {
        ["TitleBarHeight"] = "the height of a title bar of Windows",
    };

    private static readonly HashSet<string> Lines =
    [
        "OutlineThickness", "OutlineStrokeThickness", "SeparatorSize", "SeparatorThicknessTop", "SeparatorThicknessBottom",
        "TabUnderlineThickness", "TreeDropLineThickness", "TreeSelectionThickness", "TreeDropOutlineThickness",
        "CursorFrameThickness", "BadgeCountOutline",
    ];

    // A token that is a sum of other tokens: the sum, from its parts.
    private static readonly Dictionary<string, Func<object>> Sums = new()
    {
        ["TreeIndent"] = () => Size("IconSize") + Size("SpacingContent"),
        ["TreeToggleWidth"] = () => 3 * (Size("ControlHeightXS") + Size("SpacingIcons")),
        ["MarginHitArea"] = () => new Thickness(-(Size("ControlHeightMD") - Size("IconSize")) / 2),
        ["SplitterRowOverlap"] = () => new Thickness(0, -Size("SplitterSize") / 2),
        ["SpacingStitched"] = () => -Space("OutlineThickness").Left,
        ["MarginGapHalfOut"] = () => new Thickness(0, -Size("SpacingItem") / 2),
        ["MarginGapHalfOutTop"] = () => new Thickness(0, -Size("SpacingItem") / 2, 0, 0),
        ["BadgeCountOffset"] = () => new Thickness(0, 0, -Size("SpacingSM"), -Size("SpacingSM")),
        ["TextAreaHeight2"] = () => 2 * (Size("ControlHeightMD") - Size("SpacingSM")),
    };

    // The tokens off the scale that the plan of the scale does not name. Each one is a question for the owner.
    private static readonly Dictionary<string, string> Allowed = new()
    {
        ["PopupMinWidth"] = "owner question: 200, a width of a popup",
        ["PopupMaxWidth"] = "owner question: 400, a width of a popup",
        ["DialogMinWidth"] = "owner question: 380, a width of a dialog",
        ["ColorWheelSize"] = "owner question: 200, the size of the color wheel",
        ["ComboBoxDropDownWidth"] = "owner question: 266, a width of a list",
        ["PaddingControl"] = "owner question: 7, the last users are not boxes of the content panel",
        ["TitleBarButtonWidth"] = "owner decision: 46, near the window buttons of Windows",
        ["TipMaxWidth"] = "owner question: 260, a width of a tooltip",
        ["DialogTextMaxWidth"] = "owner question: 420, a width of a dialog text",
        ["LogEntryMaxWidth"] = "owner decision D3: 800, the banner width of Blender",
        ["LogEntryMinWidth"] = "owner decision D3: 240, about 30 characters",
        ["WindowOwnedWidth"] = "owner question: 640, the first size of an owned window",
        ["WindowOwnedHeight"] = "owner question: 420, the first size of an owned window",
        ["WindowPreferencesWidth"] = "owner decision: 1160, the first size of Preferences in the mockup",
        ["WindowPreferencesHeight"] = "owner decision: 640, the first size of Preferences in the mockup",
        ["TabStripWidth"] = "owner question: 140, a width of a tab strip",
        ["AddPanelWidth"] = "owner question: 240, a width of the Add panel",
        ["SettingsSyncErrorMinHeight"] = "owner question: 40, a height of the room of an error",
        ["TextButtonWidth"] = "owner question: 64, a width of a button with a short text",
        ["SearchFieldWidth"] = "owner decision: 160, the width of the search field of the tree and of the start page",
        ["StartPictureMinHeight"] = "owner decision: 260, the least height of the large picture in the mockup of the start page",
        ["NotificationWidth"] = "owner decision: 360, the width of a box in the mockup of the start page",
        ["CardProjectMinWidth"] = "owner decision: 190, the least width of a card in the mockup of the start page",
    };

    private static double Size(string key) => Tokens.Get<double>(key);

    private static Thickness Space(string key) => Tokens.Get<Thickness>(key);

    // The compiler writes the path of this file into the test assembly, so the test finds the source of the tokens.
    private static string ThisFile([CallerFilePath] string path = "") => path;

    // The key and the kind (Double or Thickness) of every size and space token of Geometry.axaml.
    private static IEnumerable<XElement> TokenElements()
    {
        var file = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, "..", "..", "CMiX.UI", "Themes", "Tokens", "Geometry.axaml"));
        return XDocument.Load(file).Root!.Elements()
            .Where(element => element.Name.LocalName is "Double" or "Thickness")
            .Where(element => !Lines.Contains(KeyOf(element)));
    }

    private static string KeyOf(XElement element) =>
        element.Attributes().Single(attribute => attribute.Name.LocalName == "Key").Value;

    private static double[] ValuesOf(XElement element)
    {
        var key = KeyOf(element);
        if (element.Name.LocalName == "Double")
            return [Size(key)];
        var space = Space(key);
        return [space.Left, space.Top, space.Right, space.Bottom];
    }

    private static bool OnTheScale(double value) => Steps.Contains(value);

    [AvaloniaFact]
    public void Read_EveryTokenOfGeometry_IsAStepOfTheScaleOrANamedSum()
    {
        var wrong = TokenElements()
            .Where(element => !Sums.ContainsKey(KeyOf(element)) && !Allowed.ContainsKey(KeyOf(element)) && !Big.ContainsKey(KeyOf(element)))
            .Where(element => !ValuesOf(element).All(OnTheScale))
            .Select(element => $"{KeyOf(element)} = {string.Join(",", ValuesOf(element))}")
            .ToList();

        Assert.True(wrong.Count == 0, "Use 0, 1, 2, 4, 8, 16 or 24, a named sum, or add the key to Allowed with its reason:"
            + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    [AvaloniaFact]
    public void Read_EachNamedSum_IsTheSumOfItsParts()
    {
        foreach (var (key, sum) in Sums)
        {
            var expected = sum();
            object actual = expected is Thickness ? Space(key) : Size(key);

            Assert.True(expected.Equals(actual), $"{key} is {actual}, the sum of its parts is {expected}.");
        }
    }

    [AvaloniaFact]
    public void Read_EachAllowedToken_IsOffTheScale()
    {
        var elements = TokenElements().ToDictionary(KeyOf);

        foreach (var key in Allowed.Keys.Concat(Big.Keys))
        {
            Assert.True(elements.ContainsKey(key), $"{key} is not a token of Geometry.axaml. Remove it from the list.");
            Assert.False(ValuesOf(elements[key]).All(OnTheScale), $"{key} is on the scale now. Remove it from the list.");
        }
    }
}
