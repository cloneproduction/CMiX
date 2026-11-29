// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Xml;
using System.Xml.Linq;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // A local value that a global style or the default of Avalonia already gives is a copy. A copy also beats a style
    // with a state, for example ToggleButton:checked > TextBlock. A Setter is not a local value and is not checked.
    // The test fails on a copy, unless it is in the list below with its reason.
    public class StyleCopyTests
    {
        // The global TextBlock style of CMiX.UI/Themes/Styles/TextBlock.axaml gives these values.
        private static readonly string[] TextBlockCopies =
        {
            "VerticalAlignment=\"Center\"",
        };

        // TopLevel, the TextBlock style and the themes of the controls give this value. It is a real value only when it stops the color of a host.
        private const string ForegroundCopy = "Foreground=\"{DynamicResource ForegroundBrush}\"";

        // Avalonia gives these values to every element.
        private static readonly string[] DefaultCopies =
        {
            "HorizontalAlignment=\"Stretch\"",
            "VerticalAlignment=\"Stretch\"",
            "IsVisible=\"True\"",
            "ClipToBounds=\"False\"",
        };

        // A file (the end of its path), the text, and why the copy stays. Take an entry out when the copy goes.
        // The test fails for an entry that no longer matches anything.
        private static readonly (string File, string Text, string Reason)[] Allowed =
        {
            ("CMiX.Studio.Avalonia/Views/Assets/AssetManager.axaml", "HorizontalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.Studio.Avalonia/Views/Beat/PanelMasterBeat.axaml", "HorizontalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.Studio.Avalonia/Views/Component/Composable/RowComposable.axaml", "Foreground=\"{DynamicResource ForegroundBrush}\"", "The selected row of ListBoxItemComposable sets ActiveForegroundBrush. The name keeps ForegroundBrush."),
            ("CMiX.Studio.Avalonia/Views/Controls/SelectorPrefab.axaml", "Foreground=\"{DynamicResource ForegroundBrush}\"", "TextBoxEditable has no Foreground in its theme. The name keeps ForegroundBrush in a host with an other color."),
            ("CMiX.Studio.Avalonia/Views/Controls/SelectorPrefab.axaml", "HorizontalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.Studio.Avalonia/Views/Managers/PanelRedisAddresses.axaml", "Foreground=\"{DynamicResource ForegroundBrush}\"", "The selected row of ListBoxItemBasic sets ActiveForegroundBrush. The address keeps ForegroundBrush."),
            ("CMiX.Studio.Avalonia/Views/ListTree/RowListTree.axaml", "ClipToBounds=\"False\"", "Step 1.6"),
            ("CMiX.Studio.Avalonia/Views/MainWindow.axaml", "Width=\"*\"", "Step 1.6"),
            ("CMiX.Studio.Avalonia/Views/Messenger/PanelSync.axaml", "HorizontalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.Studio.Avalonia/Views/Panels/PanelMainTabs.axaml", "VerticalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.Studio.Avalonia/Views/TabComposition.axaml", "IsVisible=\"True\"", "Step 1.6"),
            ("CMiX.Studio.Avalonia/Views/Tree/BadgesKindCount.axaml", "ClipToBounds=\"False\"", "Step 1.6"),
            ("CMiX.UI/Controls/String/TextBoxEditable.axaml", "HorizontalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.UI/Themes/Styles/ComboBox.axaml", "Foreground=\"{DynamicResource ForegroundBrush}\"", "The ComboBox theme has no Foreground. The chosen item keeps ForegroundBrush in a host with an other color."),
            ("CMiX.UI/Themes/Styles/ComboBox.axaml", "HorizontalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.UI/Themes/Styles/ComboBox.axaml", "VerticalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.UI/Themes/Styles/DragValue.axaml", "VerticalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.UI/Themes/Styles/Expander.axaml", "BorderThickness=\"0\"", "Step 1.6"),
            ("CMiX.UI/Themes/Styles/Expander.axaml", "ClipToBounds=\"False\"", "Step 1.6"),
            ("CMiX.UI/Themes/Styles/Expander.axaml", "HorizontalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.UI/Themes/Styles/Menu/ContextMenu.axaml", "HorizontalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.UI/Themes/Styles/Menu/ContextMenu.axaml", "Width=\"*\"", "Step 1.6"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "HorizontalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "VerticalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.UI/Themes/Styles/Tab.axaml", "HorizontalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.UI/Themes/Styles/Tab.axaml", "VerticalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.UI/Themes/Styles/TextBox.axaml", "HorizontalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.UI/Themes/Styles/TextBox.axaml", "VerticalAlignment=\"Stretch\"", "Step 1.6"),
        };

        private static string Relative(string file) => SourceTree.Relative(file).Replace('\\', '/');

        private static IEnumerable<(string File, int Line, string Text)> Copies()
        {
            foreach (var file in SourceTree.AxamlFiles())
            {
                var document = XDocument.Load(file, LoadOptions.SetLineInfo);

                foreach (var element in document.Descendants())
                {
                    foreach (var attribute in element.Attributes())
                    {
                        if (attribute.IsNamespaceDeclaration)
                            continue;

                        var text = $"{attribute.Name.LocalName}=\"{attribute.Value}\"";

                        if (IsCopy(element.Name.LocalName, text))
                            yield return (Relative(file), ((IXmlLineInfo)attribute).LineNumber, text);
                    }
                }
            }
        }

        private static bool IsCopy(string element, string text)
        {
            if (text == ForegroundCopy)
                return true;

            if (element == "TextBlock" && TextBlockCopies.Contains(text))
                return true;

            if (element == "ColumnDefinition" && text == "Width=\"*\"")
                return true;

            if (element == "BorderPositioned" && text == "BorderThickness=\"0\"")
                return true;

            return DefaultCopies.Contains(text);
        }

        private static bool IsAllowed((string File, int Line, string Text) copy) =>
            Allowed.Any(a => copy.File.EndsWith(a.File, StringComparison.Ordinal) && copy.Text == a.Text);

        [Fact]
        public void Scan_CopiesNotInTheList_AreNotFound()
        {
            var all = Copies().ToList();
            var wrong = all.Where(c => !IsAllowed(c)).Select(c => $"{c.File}:{c.Line} {c.Text}").ToList();

            Assert.True(all.Count >= Allowed.Length, "The scan found fewer copies than the list allows. The scan is broken.");
            Assert.True(wrong.Count == 0,
                "Remove the local value, the style or the default gives it. Else add it to the list with its reason:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        [Fact]
        public void Allowed_EveryEntry_IsStillInTheFiles()
        {
            var all = Copies().ToList();
            var stale = Allowed
                .Where(a => !all.Any(c => c.File.EndsWith(a.File, StringComparison.Ordinal) && c.Text == a.Text))
                .Select(a => $"{a.Text} in {a.File}")
                .ToList();

            Assert.True(stale.Count == 0, "Take these out of the list, they are gone from the files:" + Environment.NewLine + string.Join(Environment.NewLine, stale));
        }
    }
}
