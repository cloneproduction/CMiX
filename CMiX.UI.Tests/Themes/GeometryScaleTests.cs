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

namespace CMiX.UI.Tests.Themes
{
    // Every size and every space of Geometry.axaml is a step of the scale, or a sum of tokens that this test names.
    // A line (an outline, a separator, a stroke) is not a space and is not checked.
    public class GeometryScaleTests
    {
        private static readonly double[] Steps = { 0, 1, 2, 4, 8, 16, 24 };

        // A big control can take 32. Each key needs a reason.
        private static readonly Dictionary<string, string> Big = new();

        private static readonly HashSet<string> Lines = new()
        {
            "OutlineThickness", "OutlineStrokeThickness", "SeparatorSize", "SeparatorThicknessTop", "SeparatorThicknessBottom",
            "TabUnderlineThickness", "TreeDropLineThickness", "TreeSelectionThickness", "TreeDropOutlineThickness",
            "CursorFrameThickness", "KeyCapBorderThickness", "BadgeCountOutline",
        };

        // A token that is a sum of other tokens: the sum, from its parts.
        private static readonly Dictionary<string, Func<object>> Sums = new()
        {
            ["TreeIndent"] = () => Size("IconSize") + Size("SpacingContent"),
            ["TreeToggleWidth"] = () => 4 * (Size("ControlHeightXS") + Size("SpacingIcons")),
            ["MarginHitArea"] = () => new Thickness(-(Size("ControlHeightMD") - Size("IconSize")) / 2),
            ["SplitterRowOverlap"] = () => new Thickness(0, -Size("SplitterSize") / 2),
            ["SpacingStitched"] = () => -Space("OutlineThickness").Left,
            ["MarginGapHalfOut"] = () => new Thickness(0, -Size("SpacingItem") / 2),
            ["MarginGapHalfOutTop"] = () => new Thickness(0, -Size("SpacingItem") / 2, 0, 0),
            ["TextAreaHeight2"] = () => 2 * (Size("ControlHeightMD") - Size("SpacingSM")),
            ["TextAreaHeight4"] = () => 4 * (Size("ControlHeightMD") - Size("SpacingSM")),
        };

        // The tokens off the scale that the plan of the scale does not name. Each one is a question for the owner.
        private static readonly Dictionary<string, string> Allowed = new()
        {
            ["ControlHeightXL"] = "owner question: 28, the line above the active stop of a ramp shows 4 above the tip",
            ["PopupMinWidth"] = "owner question: 200, a width of a popup",
            ["PopupMaxWidth"] = "owner question: 400, a width of a popup",
            ["DialogMinWidth"] = "owner question: 380, a width of a dialog",
            ["ColorWheelSize"] = "owner question: 200, the size of the color wheel",
            ["ListResizeHandleHeight"] = "owner question: 12, the strip under a list",
            ["ComboBoxDropDownWidth"] = "owner question: 266, a width of a list",
            ["SpacingLG"] = "owner question: 12, the plan removes it with a change of CLAUDE.md",
            ["PaddingControl"] = "owner question: 7, the last users are not boxes of the content panel",
            ["GapStartLG"] = "owner question: 12, the gap of the shortcut of a tooltip",
            ["TipMaxWidth"] = "owner question: 260, a width of a tooltip",
            ["DialogTextMaxWidth"] = "owner question: 420, a width of a dialog text",
            ["PreferencesWidth"] = "owner question: 640, a size of the Preferences window",
            ["PreferencesHeight"] = "owner question: 420, a size of the Preferences window",
            ["TabStripWidth"] = "owner question: 140, a width of a tab strip",
            ["AddPanelWidth"] = "owner question: 200, a width of the Add panel",
            ["PanelSyncPeersMinHeight"] = "owner question: 50, a height of the list of peers",
            ["SettingsSyncErrorMinHeight"] = "owner question: 40, a height of the room of an error",
            ["TempoTapMinWidth"] = "owner question: 64, a width of the Tap slot",
            ["TreeSearchWidth"] = "owner question: 160, a width of the search field of the tree",
            ["BadgeCountOffset"] = "owner question: -5 and -4, the place of the count on a badge",
            ["HintStripHeight"] = "owner question: 22, the height of the hint strip",
            ["HintStripSpacing"] = "owner question: 12, the gap between two hints",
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
            {
                return new[] { Size(key) };
            }
            var space = Space(key);
            return new[] { space.Left, space.Top, space.Right, space.Bottom };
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
}
