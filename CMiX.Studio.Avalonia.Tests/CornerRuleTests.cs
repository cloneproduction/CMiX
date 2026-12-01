// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The AXAML sets no corner but CornerRadiusAll and CornerRadiusNone, uses no removed corner part and gives no template part the place None.
    public class CornerRuleTests
    {
        private const string Number = @"-?\d+(?:\.\d+)?";
        private const string Numbers = Number + @"(?:\s*,\s*" + Number + ")*";

        private static readonly string[] Keys = { "CornerRadiusAll", "CornerRadiusNone" };

        private static readonly Regex Comment = new("<!--.*?-->", RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex CornerAttribute = new(@"\bCornerRadius\s*=\s*""([^""]*)""", RegexOptions.Compiled);
        private static readonly Regex CornerSetter = new(@"Property\s*=\s*""CornerRadius""\s+Value\s*=\s*""([^""]*)""", RegexOptions.Compiled);
        private static readonly Regex CornerToken = new(@"<CornerRadius\s+x:Key\s*=\s*""([^""]*)""", RegexOptions.Compiled);
        private static readonly Regex ResourceKey = new(@"^\{\s*(?:DynamicResource|StaticResource)\s+(?:ResourceKey\s*=\s*)?([\w.]+)\s*\}$", RegexOptions.Compiled);
        private static readonly Regex NumberValue = new("^" + Numbers + "$", RegexOptions.Compiled);
        private static readonly Regex RemovedName = new(@"\b(PositionToCornerRadius|PositionToBorderThickness|BorderMask|RoundedClip)\b", RegexOptions.Compiled);
        private static readonly Regex PlaceNone = new(@"\bui:PositionedControl\.Position\s*=\s*""None""", RegexOptions.Compiled);

        // A file (the end of its path), the text, and why it stays. The test fails for an entry that no longer matches anything.
        private static readonly (string File, string Text, string Reason)[] Allowed =
        {
            ("Themes/Styles/Ramp.axaml", "ui:PositionedControl.Position=\"None\"", "The row of the ramp editor is a grid that shares its width 40 to 60 between the index and the position, so the middle parts take their place by hand."),
        };

        private static string Relative(string file) => SourceTree.Relative(file).Replace('\\', '/');

        private static string Read(string file) =>
            Comment.Replace(File.ReadAllText(file), match => new string(' ', match.Length));

        // Every CornerRadius value of the AXAML.
        private static IEnumerable<(string File, string Text, string Value)> Corners()
        {
            foreach (var file in SourceTree.AxamlFiles())
            {
                var text = Read(file);
                foreach (var match in CornerAttribute.Matches(text).Concat(CornerSetter.Matches(text)))
                    yield return (Relative(file), match.Value, match.Groups[1].Value.Trim());
            }
        }

        private static bool IsWrongValue(string value)
        {
            if (NumberValue.IsMatch(value))
                return true;

            var key = ResourceKey.Match(value);
            return key.Success && !Keys.Contains(key.Groups[1].Value);
        }

        private static bool IsInTemplate(string text, int index)
        {
            var open = text.LastIndexOf("<ControlTemplate", index, StringComparison.Ordinal);
            var close = text.LastIndexOf("</ControlTemplate>", index, StringComparison.Ordinal);
            return open > close;
        }

        private static IEnumerable<(string File, string Text)> Breaks()
        {
            foreach (var corner in Corners())
            {
                if (IsWrongValue(corner.Value))
                    yield return (corner.File, corner.Text);
            }

            foreach (var file in SourceTree.AxamlFiles())
            {
                var text = Read(file);

                foreach (Match match in CornerToken.Matches(text))
                {
                    if (!Keys.Contains(match.Groups[1].Value))
                        yield return (Relative(file), match.Value);
                }

                foreach (Match match in RemovedName.Matches(text))
                    yield return (Relative(file), match.Value);

                foreach (Match match in PlaceNone.Matches(text))
                {
                    if (IsInTemplate(text, match.Index))
                        yield return (Relative(file), match.Value);
                }
            }
        }

        private static bool IsAllowed((string File, string Text) found) =>
            Allowed.Any(a => found.File.EndsWith(a.File, StringComparison.Ordinal) && found.Text == a.Text);

        [Fact]
        public void Scan_CornersNotInTheList_AreNotFound()
        {
            var wrong = Breaks().Where(b => !IsAllowed(b)).Select(b => $"{b.Text} in {b.File}").ToList();

            Assert.True(Corners().Any(c => c.Value.Contains("CornerRadiusAll")), "The scan found no CornerRadiusAll. The scan is broken.");
            Assert.True(wrong.Count == 0,
                "Use BorderPositioned or CornerRadiusAll, or add the text to the list with its reason:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        [Fact]
        public void Allowed_EveryEntry_IsStillInTheFiles()
        {
            var all = Breaks().ToList();
            var stale = Allowed
                .Where(a => !all.Any(b => b.File.EndsWith(a.File, StringComparison.Ordinal) && b.Text == a.Text))
                .Select(a => $"{a.Text} in {a.File}")
                .ToList();

            Assert.True(stale.Count == 0, "Take these out of the list, they are gone from the files:" + Environment.NewLine + string.Join(Environment.NewLine, stale));
        }

        [Theory]
        [InlineData("3")]
        [InlineData("0")]
        [InlineData("3,3,0,0")]
        [InlineData("{DynamicResource CornerRadiusTop}")]
        [InlineData("{StaticResource CornerRadiusPanelSide}")]
        public void IsWrongValue_AFixedCorner_IsWrong(string value)
        {
            Assert.True(IsWrongValue(value));
        }

        [Theory]
        [InlineData("{DynamicResource CornerRadiusAll}")]
        [InlineData("{StaticResource CornerRadiusNone}")]
        [InlineData("{TemplateBinding CornerRadius}")]
        public void IsWrongValue_TheOneRadiusOrABinding_IsRight(string value)
        {
            Assert.False(IsWrongValue(value));
        }
    }
}
