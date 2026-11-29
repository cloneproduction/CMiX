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
            "Foreground=\"{DynamicResource ForegroundBrush}\"",
            "VerticalAlignment=\"Center\"",
        };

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
            ("CMiX.UI/Controls/String/TextBoxKeyGesture.axaml", "Foreground=\"{DynamicResource ForegroundBrush}\"", "Step 1.2"),
            ("CMiX.UI/Controls/String/TextBoxKeyGesture.axaml", "VerticalAlignment=\"Center\"", "Step 1.2"),
            ("CMiX.UI/Themes/Styles/ContentCaptioned.axaml", "Foreground=\"{DynamicResource ForegroundBrush}\"", "Step 1.2"),
            ("CMiX.UI/Themes/Styles/ContentCaptioned.axaml", "VerticalAlignment=\"Center\"", "Step 1.2"),
            ("CMiX.UI/Themes/Styles/ContentIconName.axaml", "VerticalAlignment=\"Center\"", "Step 1.2"),
            ("CMiX.UI/Themes/Styles/DragValue.axaml", "VerticalAlignment=\"Center\"", "Step 1.2"),
            ("CMiX.UI/Themes/Styles/Expander.axaml", "VerticalAlignment=\"Center\"", "Step 1.2"),
            ("CMiX.UI/Themes/Styles/Menu/ContextMenu.axaml", "VerticalAlignment=\"Center\"", "Step 1.2"),
            ("CMiX.UI/Themes/Styles/Sliders/Slider.axaml", "VerticalAlignment=\"Center\"", "Step 1.2"),
            ("CMiX.UI/Themes/Styles/ToolTip.axaml", "VerticalAlignment=\"Center\"", "Step 1.2"),
            ("CMiX.Studio.Avalonia/Views/Beat/PanelBeat.axaml", "Foreground=\"{DynamicResource ForegroundBrush}\"", "Step 1.3"),
            ("CMiX.Studio.Avalonia/Views/Beat/PanelBeat.axaml", "VerticalAlignment=\"Center\"", "Step 1.3"),
            ("CMiX.Studio.Avalonia/Views/Dialogs/DialogMessage.axaml", "Foreground=\"{DynamicResource ForegroundBrush}\"", "Step 1.3"),
            ("CMiX.Studio.Avalonia/Views/Messenger/BadgeSyncStatus.axaml", "Foreground=\"{DynamicResource ForegroundBrush}\"", "Step 1.3"),
            ("CMiX.Studio.Avalonia/Views/Messenger/BadgeSyncStatus.axaml", "VerticalAlignment=\"Center\"", "Step 1.3"),
            ("CMiX.Studio.Avalonia/Views/Messenger/PanelSync.axaml", "Foreground=\"{DynamicResource ForegroundBrush}\"", "Step 1.3"),
            ("CMiX.Studio.Avalonia/Views/Messenger/PanelSync.axaml", "VerticalAlignment=\"Center\"", "Step 1.3"),
            ("CMiX.Studio.Avalonia/Views/Messenger/SettingsSync.axaml", "Foreground=\"{DynamicResource ForegroundBrush}\"", "Step 1.3"),
            ("CMiX.Studio.Avalonia/Views/Messenger/SettingsSync.axaml", "VerticalAlignment=\"Center\"", "Step 1.3"),
            ("CMiX.Studio.Avalonia/Views/SettingsShortcut.axaml", "Foreground=\"{DynamicResource ForegroundBrush}\"", "Step 1.3"),
            ("CMiX.Studio.Avalonia/Views/Tree/BadgesKindCount.axaml", "VerticalAlignment=\"Center\"", "Step 1.3"),
            ("CMiX.Studio.Avalonia/Views/Assets/AssetManager.axaml", "HorizontalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.Studio.Avalonia/Views/Beat/PanelMasterBeat.axaml", "HorizontalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.Studio.Avalonia/Views/Controls/SelectorPrefab.axaml", "HorizontalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.Studio.Avalonia/Views/ListTree/RowListTree.axaml", "ClipToBounds=\"False\"", "Step 1.6"),
            ("CMiX.Studio.Avalonia/Views/MainWindow.axaml", "Width=\"*\"", "Step 1.6"),
            ("CMiX.Studio.Avalonia/Views/Messenger/PanelSync.axaml", "HorizontalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.Studio.Avalonia/Views/Panels/PanelMainTabs.axaml", "VerticalAlignment=\"Stretch\"", "Step 1.6"),
            ("CMiX.Studio.Avalonia/Views/TabComposition.axaml", "IsVisible=\"True\"", "Step 1.6"),
            ("CMiX.Studio.Avalonia/Views/Tree/BadgesKindCount.axaml", "ClipToBounds=\"False\"", "Step 1.6"),
            ("CMiX.UI/Controls/String/TextBoxEditable.axaml", "HorizontalAlignment=\"Stretch\"", "Step 1.6"),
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
