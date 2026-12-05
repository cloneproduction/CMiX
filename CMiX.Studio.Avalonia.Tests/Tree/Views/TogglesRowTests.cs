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
using CMiX.Studio.Avalonia.Views.Controls;
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Parts;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using static CMiX.Studio.Avalonia.Tests.Support.TreeLook;

namespace CMiX.Studio.Avalonia.Tests.Tree.Views
{
    // The toggles of a row of the tree show the right buttons for each kind of row, and the buttons change the model.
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

        private RowTree RowOf(TreeNode node) => Assert.IsType<RowTree>(view.Rows.RowOf(TreeKeys.Of(node)));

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
        public void Toggles_OfAComposableRow_AreTheSoloTheMaskTheEyeAndTheFiltersWhenItHasAFilter()
        {
            Assert.Equal(new[] { "maskToggle", "soloToggle", "visibilityToggle" }, NamesOf(RowOf(scene.NodeA).Toggles));
            Assert.Equal(new[] { "filtersToggle", "maskToggle", "soloToggle", "visibilityToggle" }, NamesOf(RowOf(Layer).Toggles));
        }

        [AvaloniaFact]
        public void Click_TheFiltersToggleOfALayer_SetsHiddenOfTheFiltersAndTheEyeOfTheFiltersRowShowsIt()
        {
            Layer.IsExpanded = true;
            window.Settle();
            var filtersRow = scene.Group<FiltersGroup>(0);

            window.Click(ToggleNamed(RowOf(Layer).Toggles, "filtersToggle"));

            Assert.True(scene.Layer.TextureModifierManager.Hidden.Value);
            Assert.True(ToggleNamed(RowOf(filtersRow).Toggles, "groupHideToggle").IsChecked);

            window.Click(ToggleNamed(RowOf(filtersRow).Toggles, "groupHideToggle"));

            Assert.False(scene.Layer.TextureModifierManager.Hidden.Value);
            Assert.False(ToggleNamed(RowOf(Layer).Toggles, "filtersToggle").IsChecked);
        }

        [AvaloniaFact]
        public void Toggles_OfALayerWithItsFiltersOnAndOff_ShowTheFilterColorThenTheDimIcon()
        {
            var on = LookOf(RowOf(Layer).Toggles).Single(look => look.Name == "filtersToggle");

            scene.Layer.TextureModifierManager.Hidden.Value = true;
            window.Settle();
            var off = LookOf(RowOf(Layer).Toggles).Single(look => look.Name == "filtersToggle");

            Assert.Equal("Filter", on.IconKey);
            Assert.Equal(Token("CategoryFilterBrush"), on.Icon);
            Assert.Equal((double)Application.Current!.FindResource("OpacityIconAction")!, on.Opacity);
            Assert.NotEqual(Token("CategoryFilterBrush"), off.Icon);
            Assert.Equal((double)Application.Current!.FindResource("OpacityIconIdle")!, off.Opacity);
        }

        [AvaloniaFact]
        public void Toggles_OfAnItemRow_AreTheSoloAndTheEye()
        {
            Layer.IsExpanded = true;
            window.Settle();

            Assert.Equal(new[] { "soloToggle", "visibilityToggle" }, NamesOf(RowOf(Entity).Toggles));
        }

        [AvaloniaFact]
        public void Arrange_TheTogglesOfALayerAndOfAGroup_PutTheEyesInOneColumn()
        {
            var layerEye = ToggleNamed(RowOf(Layer).Toggles, "visibilityToggle");
            var groupEye = ToggleNamed(RowOf(Scene.LayersOf(scene.NodeA)).Toggles, "groupHideToggle");
            var toggles = RowOf(Layer).Toggles;
            var filters = ToggleNamed(toggles, "filtersToggle");
            var solo = ToggleNamed(toggles, "soloToggle");
            var size = (double)Application.Current!.FindResource("ControlHeightXS")!;
            var gap = (double)Application.Current!.FindResource("SpacingIcons")!;

            Assert.Equal(layerEye.TranslatePoint(new Point(0, 0), window)!.Value.X, groupEye.TranslatePoint(new Point(0, 0), window)!.Value.X, 0.5);
            Assert.Equal((double)Application.Current!.FindResource("TreeToggleWidth")!, toggles.Bounds.Width, 0.5);
            Assert.Equal(gap, filters.TranslatePoint(new Point(0, 0), toggles)!.Value.X, 0.5);
            Assert.Equal(gap + size + gap, solo.TranslatePoint(new Point(0, 0), toggles)!.Value.X, 0.5);
            Assert.Equal(gap + 3 * (size + gap), layerEye.TranslatePoint(new Point(0, 0), toggles)!.Value.X, 0.5);
        }

        [AvaloniaFact]
        public void Toggles_OfASoloedRow_ShowTheSoloCheckedOnTheSoloFill()
        {
            scene.Layer.PrefabService.Solo.Value = true;
            window.Settle();

            var solo = ToggleNamed(RowOf(Layer).Toggles, "soloToggle");
            var fill = solo.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "border");
            Assert.True(solo.IsChecked);
            Assert.Equal(Token("SoloOnBrush"), ColorOf(fill.Background));
        }

        [AvaloniaFact]
        public void Toggles_OfAGroupRow_AreTheHideButtonOnly()
        {
            Assert.Equal(new[] { "groupHideToggle" }, NamesOf(RowOf(Scene.LayersOf(scene.NodeA)).Toggles));
        }

        [AvaloniaFact]
        public void Toggles_OfAHiddenRow_ShowTheEyeChecked()
        {
            scene.Layer.PrefabService.Visibility.Value = true;
            window.Settle();

            Assert.True(ToggleNamed(RowOf(Layer).Toggles, "visibilityToggle").IsChecked);
        }

        [AvaloniaFact]
        public void Toggles_UnderAHiddenParent_ShowTheEyeDimmed()
        {
            var before = LookOf(RowOf(Layer).Toggles).Single(look => look.Name == "visibilityToggle").Opacity;

            scene.A.PrefabService.Visibility.Value = true;
            window.Settle();

            var after = LookOf(RowOf(Layer).Toggles).Single(look => look.Name == "visibilityToggle").Opacity;
            Assert.True(Layer.IsUnderHiddenParent);
            Assert.Equal((double)Application.Current!.FindResource("OpacityIconAction")!, before);
            Assert.Equal((double)Application.Current!.FindResource("OpacityDisabled")!, after);
        }

        [AvaloniaFact]
        public void Hover_TheEyeUnderAHiddenParent_KeepsTheDisabledOpacity()
        {
            scene.A.PrefabService.Visibility.Value = true;
            window.Settle();
            var eye = ToggleNamed(RowOf(Layer).Toggles, "visibilityToggle");

            window.MouseMove(eye.TranslatePoint(new Point(4, 4), window)!.Value);
            window.Settle();

            Assert.True(eye.IsPointerOver);
            Assert.Equal((double)Application.Current!.FindResource("OpacityDisabled")!, LookOf(eye, RowOf(Layer).Toggles).Opacity);
        }

        [AvaloniaFact]
        public void Toggles_OfAMaskedRow_ShowTheMaskChecked()
        {
            scene.Layer.Mask.IsMask.Value = true;
            window.Settle();

            Assert.True(ToggleNamed(RowOf(Layer).Toggles, "maskToggle").IsChecked);
        }

        [AvaloniaTheory]
        [InlineData("visibilityToggle")]
        [InlineData("maskToggle")]
        [InlineData("soloToggle")]
        [InlineData("filtersToggle")]
        public void Click_AToggleOfALayer_ChangesTheModelAndBack(string name)
        {
            var before = ValueOf(name);

            window.Click(ToggleNamed(RowOf(Layer).Toggles, name));
            var after = ValueOf(name);
            window.Click(ToggleNamed(RowOf(Layer).Toggles, name));

            Assert.NotEqual(before, after);
            Assert.Equal(before, ValueOf(name));
        }

        [AvaloniaFact]
        public void Click_TheHideButtonOfAGroup_SetsHiddenOnTheListAndBack()
        {
            var group = Scene.LayersOf(scene.NodeA);
            var before = group.Group!.Manager.Hidden.Value;

            window.Click(ToggleNamed(RowOf(group).Toggles, "groupHideToggle"));
            var after = group.Group.Manager.Hidden.Value;
            window.Click(ToggleNamed(RowOf(group).Toggles, "groupHideToggle"));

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
