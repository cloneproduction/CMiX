// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests
{
    // A view and a control read a role of the theme (Colors.axaml, Brushes.axaml), never a grey and never a color.
    // A Grey...Brush, a hex color or a named color in a Background, BorderBrush, Foreground, Fill, Stroke or Color of the AXAML
    // under Views and Controls fails this test, unless it is in the list below with its reason. Transparent is not a color and is not checked.
    // The styles of CMiX.UI/Themes/Styles and of CMiX.Studio.Avalonia/Themes are checked too.
    public class ColorLiteralTests
    {
        private static readonly string[] Folders = { "CMiX.Studio.Avalonia/Views", "CMiX.UI/Controls", "CMiX.UI/Themes/Styles", "CMiX.Studio.Avalonia/Themes" };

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
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Fill=\"Black\"", "the hue colours of the wheel are not theme colours"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Fill=\"White\"", "the hue colours of the wheel are not theme colours"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Color=\"Cyan\"", "the hue colours of the wheel are not theme colours"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Color=\"Lime\"", "the hue colours of the wheel are not theme colours"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Color=\"Yellow\"", "the hue colours of the wheel are not theme colours"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Color=\"Red\"", "the hue colours of the wheel are not theme colours"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Color=\"Magenta\"", "the hue colours of the wheel are not theme colours"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Color=\"Blue\"", "the hue colours of the wheel are not theme colours"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Color=\"White\"", "the hue colours of the wheel are not theme colours"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Color=\"Black\"", "the hue colours of the wheel are not theme colours"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Stroke=\"Black\"", "the hue colours of the wheel are not theme colours"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Stroke=\"White\"", "the hue colours of the wheel are not theme colours"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "BorderBrush=\"Black\"", "the hue colours of the wheel are not theme colours"),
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

        private static readonly Regex GreyKey = new(@"\bGrey\d{3}", RegexOptions.Compiled);

        // The .axaml and .cs files of every project that is not a test project, without the build folders.
        private static IEnumerable<string> ProductionFiles()
        {
            var separator = Path.DirectorySeparatorChar.ToString();
            return Directory.EnumerateDirectories(SourceTree.Root())
                .Where(project => !project.EndsWith(".Tests", StringComparison.Ordinal) && Directory.EnumerateFiles(project, "*.csproj").Any())
                .SelectMany(project => Directory.EnumerateFiles(project, "*.*", SearchOption.AllDirectories))
                .Where(file => file.EndsWith(".axaml", StringComparison.Ordinal) || file.EndsWith(".cs", StringComparison.Ordinal))
                .Where(file => !file.Contains(separator + "obj" + separator) && !file.Contains(separator + "bin" + separator));
        }

        // The grey scale is gone. A key Grey and three digits finds no resource.
        [Fact]
        public void Scan_AGreyKeyOutsideTheTests_IsNotFound()
        {
            var files = ProductionFiles().ToList();
            var wrong = files
                .SelectMany(file => GreyKey.Matches(File.ReadAllText(file)).Select(match => $"{match.Value} in {Relative(file)}"))
                .ToList();

            Assert.True(files.Count > 100, $"Only {files.Count} files were found. The scan is broken.");
            Assert.True(wrong.Count == 0, "Use a role of Colors.axaml and Brushes.axaml:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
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
