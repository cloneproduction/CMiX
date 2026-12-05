// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Kinds;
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

namespace CMiX.Studio.Avalonia.Tests.Tree.Rows
{
    // A hidden row of the tree, and every row under a hidden card, show a fixed grey text and icon, never an opacity.
    // TogglesRowTests measures the look of the toggles of these rows.
    public class TreeHiddenLookTests : IDisposable
    {
        private readonly Scene scene = CreateScene([2], s => AddKinds(s.Layer));
        private readonly Window window;
        private readonly PanelProjectTree view;

        public TreeHiddenLookTests()
        {
            scene.Tree.SelectedNode = null;
            var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
            view = screen.View;
            window = screen.Window;
        }

        public void Dispose() => window.Close();

        private TreeNode Layer => scene.LayerNodeOfA(0);

        private TreeNode Entities => scene.Group<EntitiesGroup>(0);

        private TreeNode Entity => Entities.Children[0];

        private void HideTheLayer()
        {
            scene.Layer.PrefabService.Visibility.Value = true;
            window.Settle();
        }

        private RowTree RowOf(TreeNode node) => Assert.IsType<RowTree>(view.Rows.RowOf(node));

        private static AppIcon IconOf(RowTree row) => row.GetVisualDescendants().OfType<AppIcon>().First(icon => icon.Name == "PART_KindIcon");

        private double OpacityOf(Visual visual)
        {
            var opacity = 1.0;
            for (Visual? current = visual; current != null && !ReferenceEquals(current, window); current = current.GetVisualParent())
                opacity *= current.Opacity;
            return opacity;
        }

        private void AssertHiddenLook(RowTree row)
        {
            Assert.Equal(Token("TextMutedBrush"), TextOf(row));
            Assert.Equal(Token("IconMutedBrush"), ColorOf(IconOf(row).Foreground));
            Assert.Equal(1, OpacityOf(NameOf(row)));
            Assert.Equal(1, OpacityOf(IconOf(row)));
        }

        [AvaloniaFact]
        public void Show_AHiddenRow_HasTheHiddenTextAndIconAndNoOpacity()
        {
            HideTheLayer();

            Assert.True(Layer.IsHidden);
            AssertHiddenLook(RowOf(Layer));
        }

        [AvaloniaFact]
        public void Show_TheRowsUnderAHiddenCard_HaveTheHiddenTextAndIconAndNoOpacity()
        {
            HideTheLayer();

            Assert.True(Entity.IsUnderHiddenParent);
            AssertHiddenLook(RowOf(Entities));
            AssertHiddenLook(RowOf(Entity));
        }

        [AvaloniaFact]
        public void Show_ARowThatASoloMutesAndTheRowsUnderIt_HaveTheHiddenTextAndIconAndNoOpacity()
        {
            scene.LayerOfA(1).PrefabService.Solo.Value = true;
            window.Settle();

            Assert.True(Layer.IsMutedBySolo);
            AssertHiddenLook(RowOf(Layer));
            AssertHiddenLook(RowOf(Entity));
        }

        [AvaloniaFact]
        public void Show_ARowShownAgain_HasTheRestTextAndTheKindIcon()
        {
            HideTheLayer();

            scene.Layer.PrefabService.Visibility.Value = false;
            window.Settle();

            var kind = (ISolidColorBrush)new CategoryToneConverter().Convert(Entity, typeof(IBrush), "KindSelected", System.Globalization.CultureInfo.InvariantCulture)!;
            Assert.Equal(Token("TextQuietBrush"), TextOf(RowOf(Entity)));
            Assert.Equal(kind.Color, ColorOf(IconOf(RowOf(Entity)).Foreground));
        }

        [AvaloniaFact]
        public void Show_ARowBesideAHiddenRow_KeepsTheRestText()
        {
            HideTheLayer();

            Assert.Equal(Token("TextQuietBrush"), TextOf(RowOf(scene.LayerNodeOfA(1))));
        }
    }
}
