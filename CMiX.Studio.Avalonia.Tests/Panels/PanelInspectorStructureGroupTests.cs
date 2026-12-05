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
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Controls;
using CMiX.Studio.Avalonia.Views.Controls.Composable;
using CMiX.UI.Controls.Collection;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Parts;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Panels
{
    // The Layers group and the Compositions group show a card per item in the inspector.
    public class PanelInspectorStructureGroupTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static int CardCount(ListCardComposable list) =>
            list.GetVisualDescendants().OfType<Card>().Count();

        private static Button AddButton(ListCardComposable list) =>
            list.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "addButton");

        [AvaloniaFact]
        public void Select_TheLayersGroup_ShowsACardPerLayerAndAddsALayer()
        {
            var screen = PanelInspectorScreen.Show(windows);
            var composition = (Composition)screen.CompositionNode.Item!;
            var layersNode = screen.CompositionNode.Children.Single(group => group.Group is LayersGroup);

            screen.Select(layersNode);

            Assert.False(screen.Placeholder.IsVisible);
            Assert.IsType<LayersGroup>(screen.Editor.Content);
            var list = screen.Find<ListCardComposable>()!;
            Assert.Same(composition.LayerManager, list.DataContext);
            Assert.Equal("Add Layer", list.AddCaption);
            Assert.Equal(composition.LayerManager.ManagerData.Items.Count, CardCount(list));

            var button = AddButton(list);
            button.Command!.Execute(button.CommandParameter);
            TestServiceProviderFactory.Pump();

            Assert.Equal(2, composition.LayerManager.ManagerData.Items.Count);
            Assert.IsType<Layer>(composition.LayerManager.ManagerData.Items[1]);
            Assert.Equal(2, CardCount(list));
        }

        [AvaloniaFact]
        public void HitTest_TheGapBetweenTwoCards_IsInsideTheScroller()
        {
            var screen = PanelInspectorScreen.Show(windows);
            screen.Select(screen.CompositionNode.Children.Single(group => group.Group is LayersGroup));
            var list = screen.Find<ListCardComposable>()!;
            var button = AddButton(list);
            button.Command!.Execute(button.CommandParameter);
            TestServiceProviderFactory.Pump();
            var cards = list.GetVisualDescendants().OfType<Card>().ToList();
            Assert.Equal(2, cards.Count);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            var first = cards[0].TranslatePoint(new Point(0, cards[0].Bounds.Height), screen.Inspector)!.Value;
            var second = cards[1].TranslatePoint(new Point(0, 0), screen.Inspector)!.Value;
            Assert.True(second.Y > first.Y);

            var gap = new Point(first.X + cards[0].Bounds.Width / 2, (first.Y + second.Y) / 2);
            var hit = screen.Inspector.InputHitTest(gap) as Visual;

            Assert.NotNull(hit);
            Assert.True(hit == screen.Scroller || hit.GetVisualAncestors().Contains(screen.Scroller));
        }

        private static Color? ColorOf(AppIcon icon) => (icon.Foreground as ISolidColorBrush)?.Color;

        private static AppIcon CardIcon(ListCardComposable list) =>
            list.GetVisualDescendants().OfType<AppIcon>().First(icon => icon.Name == "PART_KindIcon");

        [AvaloniaFact]
        public void Select_TheLayersGroup_ShowsTheLayerIconInTheColorOfALayer()
        {
            var screen = PanelInspectorScreen.Show(windows);
            screen.Select(screen.LayerNode);
            var layerColor = ColorOf(screen.HeaderIcon);

            screen.Select(screen.CompositionNode.Children.Single(group => group.Group is LayersGroup));
            var icon = CardIcon(screen.Find<ListCardComposable>()!);

            Assert.True(icon.IsVisible);
            Assert.Equal("LayerScene", icon.IconKey);
            Assert.NotNull(layerColor);
            Assert.Equal(layerColor, ColorOf(icon));
        }

        [AvaloniaFact]
        public void Select_TheCompositionsGroup_ShowsTheCompositionIconInTheColorOfAComposition()
        {
            var screen = PanelInspectorScreen.Show(windows);
            screen.Select(screen.CompositionNode);
            var compositionColor = ColorOf(screen.HeaderIcon);

            screen.Select(screen.Tree.Roots.Single(group => group.Group is CompositionsGroup));
            var icon = CardIcon(screen.Find<ListCardComposable>()!);

            Assert.True(icon.IsVisible);
            Assert.Equal("Composition", icon.IconKey);
            Assert.NotNull(compositionColor);
            Assert.Equal(compositionColor, ColorOf(icon));
        }

        [AvaloniaFact]
        public void Select_TheCompositionsGroup_ShowsACardPerCompositionAndAddsAComposition()
        {
            var screen = PanelInspectorScreen.Show(windows);
            var compositions = screen.ViewModel.Project.CompositionManager;
            var count = compositions.ManagerData.Items.Count;

            screen.Select(screen.Tree.Roots.Single(group => group.Group is CompositionsGroup));

            Assert.False(screen.Placeholder.IsVisible);
            Assert.IsType<CompositionsGroup>(screen.Editor.Content);
            var list = screen.Find<ListCardComposable>()!;
            Assert.Same(compositions, list.DataContext);
            Assert.Equal("Add Composition", list.AddCaption);
            Assert.Equal(count, CardCount(list));

            var button = AddButton(list);
            button.Command!.Execute(button.CommandParameter);
            TestServiceProviderFactory.Pump();

            Assert.Equal(count + 1, compositions.ManagerData.Items.Count);
            Assert.IsType<Composition>(compositions.ManagerData.Items[count]);
            Assert.Equal(count + 1, CardCount(list));
        }
    }
}
