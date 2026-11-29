using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // Sizes come from the tokens of Geometry.axaml, so one change of the scale changes the whole UI.
    // A number written as a Height, a MinHeight, a MaxHeight, a Width, a MinWidth, a MaxWidth, a PanelMinWidth, an Indentation,
    // an Opacity or a StrokeThickness in the AXAML fails this test, unless it is in the list below with its reason. A 0 and a 1 pass.
    // A number written as a Margin, a Padding, a Spacing or a BorderThickness fails too. A zero is not checked.
    // Not checked: a ColumnDefinition, a RowDefinition, a design time attribute (d:) and the token files.
    public class SizeLiteralTests
    {
        private const string Number = @"-?\d+(?:\.\d+)?";
        private const string Numbers = Number + @"(?:\s*,\s*" + Number + ")*";
        private const string SizeNames = "Height|MinHeight|MaxHeight|Width|MinWidth|MaxWidth|PanelMinWidth|Indentation|Opacity|StrokeThickness";
        private const string TokenFolder = "CMiX.UI/Themes/Tokens/";

        private static readonly string[] TagsNotChecked = { "ColumnDefinition", "RowDefinition" };

        private static readonly Regex Comment = new("<!--.*?-->", RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex SizeAttribute = new(@"(?<![\w:])(" + SizeNames + @")\s*=\s*""(" + Number + @")""", RegexOptions.Compiled);
        private static readonly Regex SizeSetter = new(@"Property\s*=\s*""(" + SizeNames + @")""\s+Value\s*=\s*""(" + Number + @")""", RegexOptions.Compiled);
        private static readonly Regex SpaceAttribute = new(@"\b(Margin|Padding|Spacing|BorderThickness)\s*=\s*""(" + Numbers + @")""", RegexOptions.Compiled);
        private static readonly Regex SpaceSetter = new(@"Property\s*=\s*""(Margin|Padding|Spacing|BorderThickness)""\s+Value\s*=\s*""(" + Numbers + @")""", RegexOptions.Compiled);

        // A file (the end of its path), the text, and why it stays a number. Take an entry out when the number
        // becomes a token. The test fails for an entry that no longer matches anything.
        private static readonly (string File, string Text, string Reason)[] Allowed =
        {
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Height=\"12\"", "Step 2.6"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Height=\"9\"", "Step 2.6"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Height=\"10\"", "Step 2.6"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Width=\"12\"", "Step 2.6"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "StrokeThickness=\"0.2\"", "Step 2.6"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "StrokeThickness=\"0.5\"", "Step 2.6"),
            ("CMiX.Studio.Avalonia/Views/Messenger/PanelSync.axaml", "MinHeight=\"50\"", "Step 2.5"),
            ("CMiX.Studio.Avalonia/Views/Messenger/SettingsSync.axaml", "MinHeight=\"40\"", "Step 2.5"),
            ("CMiX.UI/Controls/ColorPicker/ColorPickerFull.axaml", "Width=\"16\"", "Step 2.5"),
            ("CMiX.UI/Themes/Styles/ComboBox.axaml", "Width=\"22\"", "Step 2.5"),
            ("CMiX.UI/Themes/Styles/ComboBox.axaml", "Width=\"266\"", "Step 2.5"),
            ("CMiX.UI/Themes/Styles/Menu/PopupFlyout.axaml", "Property=\"Width\" Value=\"300\"", "the width of a popup flyout, to put on the scale"),
            ("CMiX.Studio.Avalonia/Views/Dialogs/DialogMessage.axaml", "MaxWidth=\"420\"", "Step 2.3"),
            ("CMiX.Studio.Avalonia/Views/Dialogs/DialogMessage.axaml", "PanelMinWidth=\"380\"", "Step 2.3"),
            ("CMiX.Studio.Avalonia/Themes/Styles/SectionEntityTexture.axaml", "Indentation=\"4\"", "Step 2.4"),
            ("CMiX.Studio.Avalonia/Views/Texturing/MaskTexture.axaml", "Indentation=\"4\"", "Step 2.4"),
            ("CMiX.Studio.Avalonia/Views/Texturing/Texture.axaml", "Indentation=\"4\"", "Step 2.4"),
            ("CMiX.Studio.Avalonia/Views/Component/Entities/Mesh/Mesh.axaml", "Indentation=\"4\"", "Step 2.4"),
            ("CMiX.Studio.Avalonia/Views/Inspector/PanelInspector.axaml", "Opacity=\"0.5\"", "Step 2.2"),
            ("CMiX.UI/Themes/Styles/TextBox.axaml", "Opacity=\"0.5\"", "Step 2.2"),
            ("CMiX.UI/Themes/Styles/Windows/Window.axaml", "Opacity=\"0.5\"", "Step 2.2"),
            ("CMiX.UI/Controls/Collection/ListGroupedSearch.axaml", "Property=\"Opacity\" Value=\"0.5\"", "Step 2.2"),
            ("CMiX.UI/Controls/Collection/ListGroupedSearch.axaml", "Property=\"Opacity\" Value=\"0.4\"", "A disabled row is 0.4 and OpacityDisabled is 0.5. The owner decides the one value."),
            ("CMiX.Studio.Avalonia/Views/MainWindow.axaml", "Width=\"908\"", "The first size of the window."),
            ("CMiX.Studio.Avalonia/Views/MainWindow.axaml", "Height=\"1000\"", "The first size of the window."),
            ("CMiX.UI/Controls/String/TextBoxEditable.axaml", "Padding=\"4,2\"", "the text shows at the same place as the text of the edit box"),
            ("CMiX.UI/Controls/String/TextBoxEditable.axaml", "Padding=\"3,1\"", "the edit box adds its border, so the text does not move when the edit starts"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Margin=\"5\"", "room for the cursor that lies over the edge of the wheel"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Margin=\"-1,-5\"", "the thumb of the brightness slider is larger than the track"),
        };

        private static bool IsZero(Match match) =>
            match.Groups[2].Value.Split(',').All(part => double.Parse(part.Trim(), CultureInfo.InvariantCulture) == 0);

        private static bool IsZeroOrOne(Match match)
        {
            var value = double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
            return value == 0 || value == 1;
        }

        private static string Relative(string file) => SourceTree.Relative(file).Replace('\\', '/');

        private static IEnumerable<(string File, string Text)> Literals()
        {
            foreach (var file in SourceTree.AxamlFiles())
            {
                if (Relative(file).StartsWith(TokenFolder, StringComparison.Ordinal))
                    continue;

                foreach (var literal in Find(file, SizeAttribute, SizeSetter, IsZeroOrOne))
                    yield return literal;

                foreach (var literal in Find(file, SpaceAttribute, SpaceSetter, IsZero))
                    yield return literal;
            }
        }

        private static IEnumerable<(string File, string Text)> Find(string file, Regex attribute, Regex setter, Func<Match, bool> passes)
        {
            var text = Comment.Replace(File.ReadAllText(file), match => new string(' ', match.Length));

            foreach (var match in attribute.Matches(text).Concat(setter.Matches(text)))
            {
                if (passes(match))
                    continue;

                var tagStart = text.LastIndexOf('<', match.Index);
                var tag = Regex.Match(text.Substring(tagStart + 1), @"^[\w:.]+").Value;

                if (TagsNotChecked.Contains(tag))
                    continue;

                yield return (Relative(file), match.Value);
            }
        }

        private static bool IsAllowed((string File, string Text) literal) =>
            Allowed.Any(a => literal.File.EndsWith(a.File, StringComparison.Ordinal) && literal.Text == a.Text);

        [Fact]
        public void Scan_NumbersNotInTheList_AreNotFound()
        {
            var all = Literals().ToList();
            var wrong = all.Where(l => !IsAllowed(l)).Select(l => $"{l.Text} in {l.File}").ToList();

            Assert.True(all.Count >= Allowed.Length, "The scan found fewer numbers than the list allows. The scan is broken.");
            Assert.True(wrong.Count == 0,
                "Use a token of Geometry.axaml, or add the number to the list with its reason:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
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
