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
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Parts;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using static CMiX.Studio.Avalonia.Tests.Support.TreeLook;

namespace CMiX.Studio.Avalonia.Tests.Tree.Entries
{
    // A hidden entry of the tree, and every entry under a hidden card, show a fixed grey text and icon, never an opacity.
    // TogglesRowTests measures the look of the toggles of these entries.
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

        private EntryTree EntryOf(TreeNode node) => Assert.IsType<EntryTree>(view.Entries.EntryOf(node));

        private static AppIcon IconOf(EntryTree entry) => entry.GetVisualDescendants().OfType<AppIcon>().First(icon => icon.Name == "PART_KindIcon");

        private double OpacityOf(Visual visual)
        {
            var opacity = 1.0;
            for (Visual? current = visual; current != null && !ReferenceEquals(current, window); current = current.GetVisualParent())
                opacity *= current.Opacity;
            return opacity;
        }

        private void AssertHiddenLook(EntryTree entry)
        {
            Assert.Equal(Token("TextMutedBrush"), TextOf(entry));
            Assert.Equal(Token("IconMutedBrush"), ColorOf(IconOf(entry).Foreground));
            Assert.Equal(1, OpacityOf(NameOf(entry)));
            Assert.Equal(1, OpacityOf(IconOf(entry)));
        }

        [AvaloniaFact]
        public void Show_AHiddenEntry_HasTheHiddenTextAndIconAndNoOpacity()
        {
            HideTheLayer();

            Assert.True(Layer.IsHidden);
            AssertHiddenLook(EntryOf(Layer));
        }

        [AvaloniaFact]
        public void Show_TheEntriesUnderAHiddenCard_HaveTheHiddenTextAndIconAndNoOpacity()
        {
            HideTheLayer();

            Assert.True(Entity.IsUnderHiddenParent);
            AssertHiddenLook(EntryOf(Entities));
            AssertHiddenLook(EntryOf(Entity));
        }

        [AvaloniaFact]
        public void Show_AnEntryThatASoloMutesAndTheEntriesUnderIt_HaveTheHiddenTextAndIconAndNoOpacity()
        {
            scene.LayerOfA(1).PrefabService.Solo.Value = true;
            window.Settle();

            Assert.True(Layer.IsMutedBySolo);
            AssertHiddenLook(EntryOf(Layer));
            AssertHiddenLook(EntryOf(Entity));
        }

        [AvaloniaFact]
        public void Show_AnEntryShownAgain_HasTheRestTextAndTheKindIcon()
        {
            HideTheLayer();

            scene.Layer.PrefabService.Visibility.Value = false;
            window.Settle();

            var kind = (ISolidColorBrush)new CategoryToneConverter().Convert(Entity, typeof(IBrush), "KindSelected", System.Globalization.CultureInfo.InvariantCulture)!;
            Assert.Equal(Token("TextQuietBrush"), TextOf(EntryOf(Entity)));
            Assert.Equal(kind.Color, ColorOf(IconOf(EntryOf(Entity)).Foreground));
        }

        [AvaloniaFact]
        public void Show_AnEntryBesideAHiddenEntry_KeepsTheRestText()
        {
            HideTheLayer();

            Assert.Equal(Token("TextQuietBrush"), TextOf(EntryOf(scene.LayerNodeOfA(1))));
        }
    }
}
