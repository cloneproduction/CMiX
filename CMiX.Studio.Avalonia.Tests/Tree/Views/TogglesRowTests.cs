// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Parts;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using static CMiX.Studio.Avalonia.Tests.Support.TreeLook;

namespace CMiX.Studio.Avalonia.Tests.Tree.Views
{
    // The toggles of an entry of the tree show the right buttons for each kind of entry, and the buttons change the model.
    public class TogglesRowTests : IDisposable
    {
        private readonly Scene scene = CreateScene([2], s => AddKinds(s.Layer));
        private readonly Window window;
        private readonly PanelProjectTree view;

        public TogglesRowTests()
        {
            scene.Tree.SelectedNode = null;
            scene.LayerNodeOfA(0).IsExpanded = false;
            (window, view) = TreeTestScreen.Show(scene.Tree, 500, 800);
        }

        public void Dispose()
        {
            window.Close();
        }

        private sealed record ToggleLook(string? Name, bool? IsChecked, string? IconKey, Color Icon, double Opacity);

        private TreeNode Layer => scene.LayerNodeOfA(0);

        private TreeNode Entity => scene.Group<EntitiesGroup>(0).Children[0];

        private EntryTree EntryOf(TreeNode node) => Assert.IsType<EntryTree>(view.Entries.EntryOf(TreeKeys.Of(node)));

        private static IReadOnlyList<ToggleLook> LookOf(TogglesRow toggles) =>
            toggles.GetVisualDescendants().OfType<ToggleButton>().Where(toggle => toggle.IsEffectivelyVisible)
                .OrderBy(toggle => toggle.Name).Select(toggle => LookOf(toggle, toggles)).ToList();

        private static ToggleLook LookOf(ToggleButton toggle, Visual top)
        {
            var icon = toggle.GetVisualDescendants().OfType<AppIcon>().FirstOrDefault();
            if (icon == null)
            {
                var glyph = toggle.GetVisualDescendants().OfType<TextBlock>().First();
                return new ToggleLook(toggle.Name, toggle.IsChecked, glyph.Text, ColorOf(glyph.Foreground), OpacityOf(glyph, top));
            }
            return new ToggleLook(toggle.Name, toggle.IsChecked, icon.IconKey, ColorOf(icon.Foreground), OpacityOf(icon, top));
        }

        private static double OpacityOf(Visual visual, Visual top)
        {
            var opacity = 1.0;
            for (var current = visual; current != null && !ReferenceEquals(current, top.GetVisualParent()); current = current.GetVisualParent())
                opacity *= current.Opacity;
            return opacity;
        }

        private static string[] NamesOf(TogglesRow toggles) =>
            LookOf(toggles).Select(look => look.Name!).ToArray();

        private static ToggleButton ToggleNamed(TogglesRow toggles, string name) =>
            toggles.GetVisualDescendants().OfType<ToggleButton>().First(toggle => toggle.Name == name && toggle.IsEffectivelyVisible);

        [AvaloniaFact]
        public void Toggles_OfAComposableEntry_AreTheSoloTheMaskTheEyeAndTheFiltersWhenItHasAFilter()
        {
            Assert.Equal(new[] { "maskToggle", "soloToggle", "visibilityToggle" }, NamesOf(EntryOf(scene.NodeA).Toggles));
            Assert.Equal(new[] { "filtersToggle", "maskToggle", "soloToggle", "visibilityToggle" }, NamesOf(EntryOf(Layer).Toggles));
        }

        [AvaloniaFact]
        public void Click_TheFiltersToggleOfALayer_SetsHiddenOfTheFiltersAndTheEyeOfTheFiltersEntryShowsIt()
        {
            Layer.IsExpanded = true;
            window.Settle();
            var filtersEntry = scene.Group<FiltersGroup>(0);

            window.Click(ToggleNamed(EntryOf(Layer).Toggles, "filtersToggle"));

            Assert.True(scene.Layer.TextureModifierManager.Hidden.Value);
            Assert.True(ToggleNamed(EntryOf(filtersEntry).Toggles, "groupHideToggle").IsChecked);

            window.Click(ToggleNamed(EntryOf(filtersEntry).Toggles, "groupHideToggle"));

            Assert.False(scene.Layer.TextureModifierManager.Hidden.Value);
            Assert.False(ToggleNamed(EntryOf(Layer).Toggles, "filtersToggle").IsChecked);
        }

        [AvaloniaFact]
        public void Toggles_OfALayerWithItsFiltersOnAndOff_ShowTheFilterColorThenTheDimIcon()
        {
            var on = LookOf(EntryOf(Layer).Toggles).Single(look => look.Name == "filtersToggle");

            scene.Layer.TextureModifierManager.Hidden.Value = true;
            window.Settle();
            var off = LookOf(EntryOf(Layer).Toggles).Single(look => look.Name == "filtersToggle");

            Assert.Equal("Filter", on.IconKey);
            Assert.Equal(Token("CategoryFilterBrush"), on.Icon);
            Assert.Equal((double)Application.Current!.FindResource("OpacityIconAction")!, on.Opacity);
            Assert.NotEqual(Token("CategoryFilterBrush"), off.Icon);
            Assert.Equal((double)Application.Current!.FindResource("OpacityIconIdle")!, off.Opacity);
        }

        [AvaloniaFact]
        public void Toggles_OfAnItemEntry_AreTheSoloAndTheEye()
        {
            Layer.IsExpanded = true;
            window.Settle();

            Assert.Equal(new[] { "soloToggle", "visibilityToggle" }, NamesOf(EntryOf(Entity).Toggles));
        }

        [AvaloniaFact]
        public void Arrange_TheTogglesOfALayerAndOfAGroup_PutTheEyesInOneColumn()
        {
            var layerEye = ToggleNamed(EntryOf(Layer).Toggles, "visibilityToggle");
            var groupEye = ToggleNamed(EntryOf(Scene.LayersOf(scene.NodeA)).Toggles, "groupHideToggle");
            var toggles = EntryOf(Layer).Toggles;
            var filters = ToggleNamed(toggles, "filtersToggle");
            var solo = ToggleNamed(toggles, "soloToggle");
            var size = (double)Application.Current!.FindResource("ControlHeightXS")!;
            var gap = (double)Application.Current!.FindResource("SpacingIcons")!;

            Assert.Equal(layerEye.TranslatePoint(new Point(0, 0), window)!.Value.X, groupEye.TranslatePoint(new Point(0, 0), window)!.Value.X, 0.5);
            Assert.Equal((double)Application.Current!.FindResource("TreeToggleWidth")!, toggles.Bounds.Width, 0.5);
            Assert.Equal(gap, filters.TranslatePoint(new Point(0, 0), toggles)!.Value.X, 0.5);
            Assert.Equal(gap + 2 * (size + gap), solo.TranslatePoint(new Point(0, 0), toggles)!.Value.X, 0.5);
            Assert.Equal(gap + 3 * (size + gap), layerEye.TranslatePoint(new Point(0, 0), toggles)!.Value.X, 0.5);
        }

        [AvaloniaFact]
        public void Toggles_OfASoloedEntry_ShowTheSoloCheckedOnTheSoloFill()
        {
            scene.Layer.PrefabService.Solo.Value = true;
            window.Settle();

            var solo = ToggleNamed(EntryOf(Layer).Toggles, "soloToggle");
            var fill = solo.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "border");
            Assert.True(solo.IsChecked);
            Assert.Equal(Token("SoloOnBrush"), ColorOf(fill.Background));
        }

        [AvaloniaFact]
        public void Toggles_OfAGroupEntry_AreTheHideButtonOnly()
        {
            Assert.Equal(new[] { "groupHideToggle" }, NamesOf(EntryOf(Scene.LayersOf(scene.NodeA)).Toggles));
        }

        [AvaloniaFact]
        public void Toggles_OfAHiddenEntry_ShowTheEyeChecked()
        {
            scene.Layer.PrefabService.Visibility.Value = true;
            window.Settle();

            Assert.True(ToggleNamed(EntryOf(Layer).Toggles, "visibilityToggle").IsChecked);
        }

        [AvaloniaFact]
        public void Toggles_UnderAHiddenParent_ShowTheEyeDimmed()
        {
            var before = LookOf(EntryOf(Layer).Toggles).Single(look => look.Name == "visibilityToggle").Opacity;

            scene.A.PrefabService.Visibility.Value = true;
            window.Settle();

            var after = LookOf(EntryOf(Layer).Toggles).Single(look => look.Name == "visibilityToggle").Opacity;
            Assert.True(Layer.IsUnderHiddenParent);
            Assert.Equal((double)Application.Current!.FindResource("OpacityIconAction")!, before);
            Assert.Equal((double)Application.Current!.FindResource("OpacityDisabled")!, after);
        }

        [AvaloniaFact]
        public void Hover_TheEyeUnderAHiddenParent_KeepsTheDisabledOpacity()
        {
            scene.A.PrefabService.Visibility.Value = true;
            window.Settle();
            var eye = ToggleNamed(EntryOf(Layer).Toggles, "visibilityToggle");

            window.MouseMove(eye.TranslatePoint(new Point(4, 4), window)!.Value);
            window.Settle();

            Assert.True(eye.IsPointerOver);
            Assert.Equal((double)Application.Current!.FindResource("OpacityDisabled")!, LookOf(eye, EntryOf(Layer).Toggles).Opacity);
        }

        [AvaloniaFact]
        public void Toggles_OfAMaskedEntry_ShowTheMaskChecked()
        {
            scene.Layer.Mask.IsMask.Value = true;
            window.Settle();

            Assert.True(ToggleNamed(EntryOf(Layer).Toggles, "maskToggle").IsChecked);
        }

        [AvaloniaTheory]
        [InlineData("visibilityToggle")]
        [InlineData("maskToggle")]
        [InlineData("soloToggle")]
        [InlineData("filtersToggle")]
        public void Click_AToggleOfALayer_ChangesTheModelAndBack(string name)
        {
            var before = ValueOf(name);

            window.Click(ToggleNamed(EntryOf(Layer).Toggles, name));
            var after = ValueOf(name);
            window.Click(ToggleNamed(EntryOf(Layer).Toggles, name));

            Assert.NotEqual(before, after);
            Assert.Equal(before, ValueOf(name));
        }

        [AvaloniaFact]
        public void Click_TheHideButtonOfAGroup_SetsHiddenOnTheListAndBack()
        {
            var group = Scene.LayersOf(scene.NodeA);
            var before = group.Group!.Manager.Hidden.Value;

            window.Click(ToggleNamed(EntryOf(group).Toggles, "groupHideToggle"));
            var after = group.Group.Manager.Hidden.Value;
            window.Click(ToggleNamed(EntryOf(group).Toggles, "groupHideToggle"));

            Assert.NotEqual(before, after);
            Assert.Equal(before, group.Group.Manager.Hidden.Value);
        }

        private bool ValueOf(string name)
        {
            if (name == "maskToggle")
                return scene.Layer.Mask.IsMask.Value;
            if (name == "soloToggle")
                return scene.Layer.PrefabService.Solo.Value;
            if (name == "filtersToggle")
                return scene.Layer.TextureModifierManager.Hidden.Value;
            return scene.Layer.PrefabService.Visibility.Value;
        }
    }
}
