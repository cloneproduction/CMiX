// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.String;
using CMiX.UI.Rows;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests
{
    // The list of cards shows one card per layer, with the name of the layer as title and its Alpha as body.
    public class ListCardComposableTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private (PrefabManager Layers, ListCardComposable View) Show(int count) => Show(count, out _);

        private (PrefabManager Layers, ListCardComposable View) Show(int count, out Window window)
        {
            var provider = TestServiceProviderFactory.Create();
            var compositions = provider.GetRequiredService<PrefabManager>();
            compositions.AddItem(typeof(Composition));
            var layers = ((Composition)compositions.SelectedItem).LayerManager;
            for (var i = 0; i < count; i++)
                layers.AddItem(typeof(Layer));

            var view = new ListCardComposable { ItemType = typeof(Layer), AddCaption = "Add Layer", DataContext = layers };
            window = windows.Add(new Window { Content = view, Width = 400, Height = 600 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return (layers, view);
        }

        private static List<PanelItem> Cards(ListCardComposable view) =>
            view.GetVisualDescendants().OfType<PanelItem>().ToList();

        private static Button AddButton(ListCardComposable view) =>
            view.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "addButton");

        [AvaloniaFact]
        public void Show_ACompositionWithThreeLayers_ShowsOneCardPerLayer()
        {
            var (layers, view) = Show(3);

            Assert.Equal(layers.ManagerData.Items.Count, Cards(view).Count);
        }

        [AvaloniaFact]
        public void Show_ACard_UsesTheCardTheme()
        {
            var (_, view) = Show(1);

            var theme = (ControlTheme)Application.Current!.FindResource("PanelItemComposable")!;
            Assert.Same(theme, Cards(view).Single().Theme);
        }

        [AvaloniaFact]
        public void Show_ACard_ShowsTogglesComposableInTheSlot()
        {
            var (layers, view) = Show(1);
            var card = Cards(view).Single();

            var header = card.GetVisualDescendants().OfType<RowContent>().Single(row => row.Name == "PART_Header");
            var toggles = Assert.IsType<TogglesComposable>(header.Toggles);

            Assert.True(toggles.IsEffectivelyVisible);
            Assert.Same(layers.ManagerData.Items.Single(), toggles.DataContext);
        }

        [AvaloniaFact]
        public void Show_EachCard_IsBoundToItsLayer()
        {
            var (layers, view) = Show(3);

            var cards = Cards(view);

            Assert.Equal(layers.ManagerData.Items.Cast<object>(), cards.Select(card => card.DataContext));
            Assert.Equal(layers.ManagerData.Items.Cast<Layer>().Select(layer => layer.PrefabService.Name.Value), cards.Select(card => card.Title));
        }

        [AvaloniaFact]
        public void Show_AListWithAnIcon_GivesEachCardHeaderTheKeyAndTheBrush()
        {
            var (_, view) = Show(2);
            var brush = new SolidColorBrush(Colors.Orange);

            view.IconKey = "LayerScene";
            view.IconBrush = brush;
            Dispatcher.UIThread.RunJobs();

            var cards = Cards(view);
            Assert.All(cards, card => Assert.Equal("LayerScene", card.IconKey));
            Assert.All(cards, card => Assert.Same(brush, card.IconBrush));
        }

        [AvaloniaFact]
        public void Show_TheBodyOfACard_IsTheSettingsOfItsLayer()
        {
            var (layers, view) = Show(1);
            var layer = (Layer)layers.ManagerData.Items.Single();

            var settings = Assert.IsType<SettingsComposable>(Cards(view).Single().Content);

            Assert.Same(layer, settings.DataContext);
            var alpha = settings.GetVisualDescendants().OfType<SliderCMiX>().Single(slider => slider.Caption == "Alpha");
            layer.Compositing.Opacity.Value = 0.25f;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0.25, alpha.Value, 3);
        }

        [AvaloniaFact]
        public void Show_TheList_HoldsTheReorderServiceOfTheManager()
        {
            var (layers, view) = Show(2);

            var items = view.GetVisualDescendants().OfType<ItemsControl>().First();

            Assert.Same(layers.ManagerReorderService, ListBoxReorder.GetService(items));
        }

        [AvaloniaFact]
        public void Click_TheAddButton_AddsALayer()
        {
            var (layers, view) = Show(1);
            var button = AddButton(view);

            Assert.Equal("Add Layer", ToolTip.GetTip(button));
            button.Command!.Execute(button.CommandParameter);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(2, layers.ManagerData.Items.Count);
            Assert.IsType<Layer>(layers.ManagerData.Items[1]);
            Assert.Equal(2, Cards(view).Count);
        }

        [AvaloniaFact]
        public void Click_TheHeaderOfACard_SelectsItsLayer()
        {
            var (layers, view) = Show(2, out var window);
            var card = Cards(view)[1];
            var name = card.GetVisualDescendants().OfType<TextBoxEditable>().First();

            var point = name.TranslatePoint(new Point(2, 2), window)!.Value;
            window.MouseMove(point);
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Same(layers.ManagerData.Items[1], layers.SelectedItem);
            Assert.Contains(":selected", card.Classes);
        }

        [AvaloniaFact]
        public void Click_TheHeaderOfACard_FillsItsHeaderWithTheSelectedFill()
        {
            var (_, view) = Show(2, out var window);
            var cards = Cards(view);
            var name = cards[1].GetVisualDescendants().OfType<TextBoxEditable>().First();
            var point = name.TranslatePoint(new Point(2, 2), window)!.Value;
            window.MouseMove(point);
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            window.MouseMove(new Point(395, 595));
            Dispatcher.UIThread.RunJobs();

            Color Fill(PanelItem card) => Assert.IsAssignableFrom<ISolidColorBrush>(
                card.GetVisualDescendants().OfType<BorderPositioned>().Single(part => part.Name == "mainBorder").Background).Color;

            Assert.Equal(((ISolidColorBrush)Application.Current!.FindResource("RowSelectedBrush")!).Color, Fill(cards[1]));
            Assert.Equal(Colors.Transparent, Fill(cards[0]));
        }

        [AvaloniaFact]
        public void RightClick_ACard_OpensTheRowMenu()
        {
            var (_, view) = Show(1);
            var card = Cards(view).Single();

            card.RaiseEvent(new ContextRequestedEventArgs { Source = card });
            Dispatcher.UIThread.RunJobs();

            Assert.Contains(card.ContextMenu!.Items.OfType<MenuItem>(), row => Equals(row.Header, "Duplicate"));
        }
    }
}
