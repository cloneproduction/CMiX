using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // Sizes come from the tokens of Geometry.axaml, so one change of the scale changes the whole UI.
    // A number written as a Height, a MinHeight, a MaxHeight, a Width, a MinWidth or a MaxWidth in the AXAML fails this test,
    // unless it is in the list below with its reason. A number written as a Margin, a Padding or a Spacing fails too,
    // except in the files of FilesToMigrate. A zero is not a size and is not checked. The size of a Window is not a size of the UI and is not checked.
    public class SizeLiteralTests
    {
        private const string Number = @"-?\d+(?:\.\d+)?";
        private const string Numbers = Number + @"(?:\s*,\s*" + Number + ")*";

        private static readonly Regex Comment = new("<!--.*?-->", RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex SizeAttribute = new(@"\b(Height|MinHeight|MaxHeight|Width|MinWidth|MaxWidth)\s*=\s*""(" + Number + @")""", RegexOptions.Compiled);
        private static readonly Regex SizeSetter = new(@"Property\s*=\s*""(Height|MinHeight|MaxHeight|Width|MinWidth|MaxWidth)""\s+Value\s*=\s*""(" + Number + @")""", RegexOptions.Compiled);
        private static readonly Regex SpaceAttribute = new(@"\b(Margin|Padding|Spacing)\s*=\s*""(" + Numbers + @")""", RegexOptions.Compiled);
        private static readonly Regex SpaceSetter = new(@"Property\s*=\s*""(Margin|Padding|Spacing)""\s+Value\s*=\s*""(" + Numbers + @")""", RegexOptions.Compiled);

        // The files whose spaces are not tokens yet (docs/layout-audit.md). Take a file out when it is clean.
        // The test fails for a file that is clean and still in the list.
        private static readonly string[] FilesToMigrate =
        {
            "CMiX.Studio.Avalonia/Themes/Styles/ComposableListBox.axaml",
            "CMiX.Studio.Avalonia/Themes/Styles/FrameMeshShape.axaml",
            "CMiX.Studio.Avalonia/Themes/Styles/SectionEntityModifiers.axaml",
            "CMiX.Studio.Avalonia/Themes/Styles/SectionEntityTexture.axaml",
            "CMiX.Studio.Avalonia/Themes/Styles/TypeWriter.axaml",
            "CMiX.Studio.Avalonia/Views/Beat/Easing.axaml",
            "CMiX.Studio.Avalonia/Views/Beat/PanelBeat.axaml",
            "CMiX.Studio.Avalonia/Views/Beat/PanelMasterBeat.axaml",
            "CMiX.Studio.Avalonia/Views/Beat/Quantize.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Composable/ListComposable.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Composable/RowComposable.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Composable/SettingsComposableMask.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Composition/Composition.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Entities/Camera/CameraSettings.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Entities/FullscreenQuad.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Entities/Light/LightDirectional.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Entities/Light/LightEntity.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Entities/Light/LightPoint.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Entities/Light/LightSettings.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Entities/Light/LightSpot.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Entities/Mesh/Mesh.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Entities/Mesh/MeshPlane.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Entities/Mesh/ScaleOffset.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Entities/Mesh/Text3D.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Entities/ModelEntity.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Entities/PanelAddEntity.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Entities/TextEntity.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Layer/AmbientOcclusion.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Layer/LocalReflection.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Layer/TabLayerEntity.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Layer/TabLayerPostFX.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Material/Material.axaml",
            "CMiX.Studio.Avalonia/Views/Component/Material/MaterialSettings.axaml",
            "CMiX.Studio.Avalonia/Views/Controls/SelectorPrefab.axaml",
            "CMiX.Studio.Avalonia/Views/Dialogs/DialogMessage.axaml",
            "CMiX.Studio.Avalonia/Views/Inspector/PanelInspector.axaml",
            "CMiX.Studio.Avalonia/Views/MainWindow.axaml",
            "CMiX.Studio.Avalonia/Views/Managers/EditorPrefabSlot.axaml",
            "CMiX.Studio.Avalonia/Views/Managers/ListPrefabSlot.axaml",
            "CMiX.Studio.Avalonia/Views/Managers/PanelOutputMappings.axaml",
            "CMiX.Studio.Avalonia/Views/Managers/PanelRedisAddresses.axaml",
            "CMiX.Studio.Avalonia/Views/Menus/MenuMain.axaml",
            "CMiX.Studio.Avalonia/Views/Messenger/PanelSync.axaml",
            "CMiX.Studio.Avalonia/Views/Messenger/SettingsSync.axaml",
            "CMiX.Studio.Avalonia/Views/Modifiers/ModifierManager.axaml",
            "CMiX.Studio.Avalonia/Views/Modifiers/Text/CharWriterModifier.axaml",
            "CMiX.Studio.Avalonia/Views/Modifiers/Text/SplitModifier.axaml",
            "CMiX.Studio.Avalonia/Views/Modulation/PanelModulatable.axaml",
            "CMiX.Studio.Avalonia/Views/Panels/PanelMainTabs.axaml",
            "CMiX.Studio.Avalonia/Views/Panels/PanelSide.axaml",
            "CMiX.Studio.Avalonia/Views/SettingsShortcut.axaml",
            "CMiX.Studio.Avalonia/Views/Texturing/Filter/Invert.axaml",
            "CMiX.Studio.Avalonia/Views/Texturing/Filter/Kuwahara.axaml",
            "CMiX.Studio.Avalonia/Views/Texturing/Filter/PanelFilter.axaml",
            "CMiX.Studio.Avalonia/Views/Texturing/Filter/Pulse.axaml",
            "CMiX.Studio.Avalonia/Views/Texturing/Filter/Threshold.axaml",
            "CMiX.Studio.Avalonia/Views/Texturing/MaskTexture.axaml",
            "CMiX.Studio.Avalonia/Views/Texturing/Source/Gradient.axaml",
            "CMiX.Studio.Avalonia/Views/Texturing/Source/TouchBlob.axaml",
            "CMiX.Studio.Avalonia/Views/Texturing/Source/TypeWriter.axaml",
            "CMiX.Studio.Avalonia/Views/Texturing/Texture.axaml",
            "CMiX.Studio.Avalonia/Views/Texturing/TextureSlot.axaml",
            "CMiX.Studio.Avalonia/Views/Tree/BadgesKindCount.axaml",
            "CMiX.UI/Controls/Collection/ListBoxEditable.axaml",
            "CMiX.UI/Controls/Collection/ListBoxRepository.axaml",
            "CMiX.UI/Controls/Collection/ListGroupedSearch.axaml",
            "CMiX.UI/Controls/Collection/ListItemIcon.axaml",
            "CMiX.UI/Controls/Collection/ListItemPicker.axaml",
            "CMiX.UI/Controls/Collection/ListPanelItem.axaml",
            "CMiX.UI/Controls/Collection/ListSearchableItemPicker.axaml",
            "CMiX.UI/Controls/ColorPicker/ColorPickerFull.axaml",
            "CMiX.UI/Controls/ColorPicker/ColorPickerSliders.axaml",
            "CMiX.UI/Controls/Number/RangeValue.axaml",
            "CMiX.UI/Controls/Parts/TextBoxSearch.axaml",
            "CMiX.UI/Controls/Path/ComboBoxPath.axaml",
            "CMiX.UI/Controls/String/EditableValue.axaml",
            "CMiX.UI/Controls/String/TextBoxEditable.axaml",
            "CMiX.UI/Controls/String/TextBoxKeyGesture.axaml",
            "CMiX.UI/Controls/Vector/AxisSelector2.axaml",
            "CMiX.UI/Controls/Vector/AxisSelector3.axaml",
            "CMiX.UI/Themes/Styles/Button.axaml",
            "CMiX.UI/Themes/Styles/ComboBox.axaml",
            "CMiX.UI/Themes/Styles/ContentCaptioned.axaml",
            "CMiX.UI/Themes/Styles/DragValue.axaml",
            "CMiX.UI/Themes/Styles/Expander.axaml",
            "CMiX.UI/Themes/Styles/ListBox.axaml",
            "CMiX.UI/Themes/Styles/Menu/ContextMenu.axaml",
            "CMiX.UI/Themes/Styles/Menu/DropdownFrame.axaml",
            "CMiX.UI/Themes/Styles/Menu/Menu.axaml",
            "CMiX.UI/Themes/Styles/Menu/PopupFrame.axaml",
            "CMiX.UI/Themes/Styles/NumericInput.axaml",
            "CMiX.UI/Themes/Styles/PanelItem.axaml",
            "CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml",
            "CMiX.UI/Themes/Styles/Sliders/Slider.axaml",
            "CMiX.UI/Themes/Styles/Tab.axaml",
            "CMiX.UI/Themes/Styles/TextBox.axaml",
            "CMiX.UI/Themes/Styles/ToggleButton.axaml",
            "CMiX.UI/Themes/Styles/ToolTip.axaml",
        };

        // A file (the end of its path), the text, and why it stays a number. Take an entry out when the number
        // becomes a token. The test fails for an entry that no longer matches anything.
        private static readonly (string File, string Text, string Reason)[] Allowed =
        {
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Height=\"12\"", "the cursor of the color wheel is drawn, it is not a control"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Height=\"9\"", "a thumb of the color wheel is drawn, it is not a control"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Height=\"10\"", "a thumb of the color wheel is drawn, it is not a control"),
            ("CMiX.Studio.Avalonia/Views/Messenger/PanelSync.axaml", "MinHeight=\"50\"", "room for the list of peers, to put on the scale"),
            ("CMiX.Studio.Avalonia/Views/Messenger/SettingsSync.axaml", "MinHeight=\"40\"", "room for an error message, to put on the scale"),
            ("CMiX.UI/Themes/Styles/Sliders/ColorPickerWheel.axaml", "Width=\"12\"", "the cursor of the color wheel is drawn, it is not a control"),
            ("CMiX.UI/Controls/ColorPicker/ColorPickerFull.axaml", "Width=\"16\"", "the slider at the side of the color wheel, to put on the scale"),
            ("CMiX.UI/Themes/Styles/ComboBox.axaml", "Width=\"22\"", "the toggle of the combo box, to put on the scale"),
            ("CMiX.UI/Themes/Styles/ComboBox.axaml", "Width=\"266\"", "the drop down of the combo box, to put on the scale"),
            ("CMiX.UI/Themes/Styles/Menu/PopupFlyout.axaml", "Property=\"Width\" Value=\"300\"", "the width of a popup flyout, to put on the scale"),
            ("CMiX.Studio.Avalonia/Views/Dialogs/DialogMessage.axaml", "MaxWidth=\"420\"", "the line length of a message, to put on the scale"),
            ("CMiX.Studio.Avalonia/Views/MainWindow.axaml", "MinWidth=\"240\"", "the least width of the tree and of the tabs, to put on the scale"),
        };

        private static bool IsZero(Match match) =>
            match.Groups[2].Value.Split(',').All(part => double.Parse(part.Trim(), CultureInfo.InvariantCulture) == 0);

        private static string Relative(string file) => SourceTree.Relative(file).Replace('\\', '/');

        private static IEnumerable<(string File, string Text)> Literals()
        {
            foreach (var file in SourceTree.AxamlFiles())
            {
                foreach (var literal in Find(file, SizeAttribute, SizeSetter))
                    yield return literal;

                if (FilesToMigrate.Contains(Relative(file)))
                    continue;

                foreach (var literal in Find(file, SpaceAttribute, SpaceSetter))
                    yield return literal;
            }
        }

        private static IEnumerable<(string File, string Text)> Find(string file, Regex attribute, Regex setter)
        {
            var text = Comment.Replace(File.ReadAllText(file), match => new string(' ', match.Length));

            foreach (var match in attribute.Matches(text).Concat(setter.Matches(text)))
            {
                if (IsZero(match))
                    continue;

                var tagStart = text.LastIndexOf('<', match.Index);
                var tag = Regex.Match(text.Substring(tagStart + 1), @"^[\w:.]+").Value;

                if (tag == "Window")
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

        [Fact]
        public void FilesToMigrate_EveryFile_Exists()
        {
            var root = SourceTree.Root();

            Assert.All(FilesToMigrate, file => Assert.True(File.Exists(Path.Combine(root, file)), file));
        }

        [Fact]
        public void FilesToMigrate_EveryFile_StillHasANumber()
        {
            var root = SourceTree.Root();
            var clean = FilesToMigrate.Where(file => !Find(Path.Combine(root, file), SpaceAttribute, SpaceSetter).Any()).ToList();

            Assert.True(clean.Count == 0, "Take these out of FilesToMigrate, they are clean:" + Environment.NewLine + string.Join(Environment.NewLine, clean));
        }
    }
}
