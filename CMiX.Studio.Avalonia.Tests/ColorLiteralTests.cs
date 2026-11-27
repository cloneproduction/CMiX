// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // A view and a control read a role of the theme (Colors.axaml, Brushes.axaml), never a grey and never a color.
    // A Grey...Brush, a hex color or a named color in a Background, BorderBrush, Foreground, Fill, Stroke or Color of the AXAML
    // under Views and Controls fails this test, unless it is in the list below with its reason. Transparent is not a color and is not checked.
    // The styles of CMiX.UI/Themes/Styles are not checked yet: phase 3 of the theme plan converts them one widget at a time.
    public class ColorLiteralTests
    {
        private static readonly string[] Folders = { "CMiX.Studio.Avalonia/Views", "CMiX.UI/Controls" };

        private const string ColorProperty = "(?:Background|BorderBrush|Foreground|Fill|Stroke|Color)";
        private const string Literal = @"(?:#[0-9A-Fa-f]{6}|#[0-9A-Fa-f]{8}|[A-Za-z]+)";

        private static readonly Regex Comment = new("<!--.*?-->", RegexOptions.Singleline | RegexOptions.Compiled);
        // The Value of a Setter is found with its Property by GreySetter, so the attribute pattern skips it.
        private static readonly Regex GreyAttribute = new(@"\b(?!Value\b)\w+\s*=\s*""\{(?:Static|Dynamic)Resource Grey\d+Brush\}""", RegexOptions.Compiled);
        private static readonly Regex GreySetter = new(@"Property\s*=\s*""\w+""\s+Value\s*=\s*""\{(?:Static|Dynamic)Resource Grey\d+Brush\}""", RegexOptions.Compiled);
        private static readonly Regex ColorAttribute = new(@"\b" + ColorProperty + @"\s*=\s*""(" + Literal + @")""", RegexOptions.Compiled);
        private static readonly Regex ColorSetter = new(@"Property\s*=\s*""" + ColorProperty + @"""\s+Value\s*=\s*""(" + Literal + @")""", RegexOptions.Compiled);

        // A file (the end of its path), the text, and why it stays. Take an entry out when the text becomes a role.
        // The test fails for an entry that no longer matches anything.
        private static readonly (string File, string Text, string Reason)[] Allowed =
        {
            ("CMiX.Studio.Avalonia/Views/Beat/PanelBeat.axaml", "Background=\"{DynamicResource Grey500Brush}\"", "the track of the beat is a fill, no surface role has this grey yet, phase 3"),
            ("CMiX.Studio.Avalonia/Views/Beat/PanelBeat.axaml", "Background=\"{DynamicResource Grey700Brush}\"", "no role yet, phase 3"),
            ("CMiX.Studio.Avalonia/Views/Controls/SelectorPrefab.axaml", "BorderBrush=\"{DynamicResource Grey300Brush}\"", "the line of the name box, no outline role has this grey yet, phase 3"),
            ("CMiX.Studio.Avalonia/Views/Modulation/PanelModulatable.axaml", "PanelBackground=\"{DynamicResource Grey400Brush}\"", "the fill of the modulator list, no surface role has this grey yet, phase 3"),
            ("CMiX.Studio.Avalonia/Views/Texturing/Filter/PanelFilter.axaml", "PanelBackground=\"{DynamicResource Grey400Brush}\"", "the fill of the modulator list, no surface role has this grey yet, phase 3"),
            ("CMiX.UI/Controls/Enum/ComboBoxCaptioned.axaml", "Background=\"{DynamicResource Grey500Brush}\"", "the fill of the combo box, no surface role has this grey yet, phase 3"),
            ("CMiX.UI/Controls/Path/ComboBoxPath.axaml", "Background=\"{DynamicResource Grey500Brush}\"", "the fill of the combo box, no surface role has this grey yet, phase 3"),
            ("CMiX.UI/Controls/Parts/TextBoxSearch.axaml", "Property=\"BorderBrush\" Value=\"{DynamicResource Grey700Brush}\"", "no role yet, phase 3"),
            ("CMiX.UI/Controls/Collection/ListGroupedSearch.axaml", "Property=\"Foreground\" Value=\"{DynamicResource Grey900Brush}\"", "no role yet, phase 3"),
        };

        private static string Relative(string file) => SourceTree.Relative(file).Replace('\\', '/');

        private static bool IsScanned(string file) => Folders.Any(folder => Relative(file).StartsWith(folder + "/", StringComparison.Ordinal));

        private static IEnumerable<(string File, string Text)> Literals()
        {
            foreach (var file in SourceTree.AxamlFiles().Where(IsScanned))
            {
                var text = Comment.Replace(File.ReadAllText(file), match => new string(' ', match.Length));

                foreach (var match in GreyAttribute.Matches(text).Concat(GreySetter.Matches(text)))
                    yield return (Relative(file), match.Value);

                foreach (var match in ColorAttribute.Matches(text).Concat(ColorSetter.Matches(text)))
                {
                    if (match.Groups[1].Value == "Transparent")
                        continue;

                    yield return (Relative(file), match.Value);
                }
            }
        }

        private static bool IsAllowed((string File, string Text) literal) =>
            Allowed.Any(a => literal.File.EndsWith(a.File, StringComparison.Ordinal) && literal.Text == a.Text);

        [Fact]
        public void Scan_ColorsNotInTheList_AreNotFound()
        {
            var all = Literals().ToList();
            var wrong = all.Where(l => !IsAllowed(l)).Select(l => $"{l.Text} in {l.File}").ToList();

            Assert.True(all.Count >= Allowed.Length, "The scan found fewer colors than the list allows. The scan is broken.");
            Assert.True(wrong.Count == 0,
                "Use a role of Colors.axaml and Brushes.axaml, or add the color to the list with its reason:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        [Fact]
        public void Allowed_EveryEntry_IsStillInTheFiles()
        {
            var all = Literals().ToList();
            var stale = Allowed
                .Where(a => !all.Any(l => l.File.EndsWith(a.File, StringComparison.Ordinal) && l.Text == a.Text))
                .Select(a => $"{a.Text} in {a.File}")
                .ToList();

            Assert.True(stale.Count == 0, "Take these out of the list, they are gone from the files:" + Environment.NewLine + string.Join(Environment.NewLine, stale));
        }
    }
}
