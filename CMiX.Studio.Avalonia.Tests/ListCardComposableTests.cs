// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Controls.Number;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests
{
    // The list of cards shows one card per layer, with the row of the layer as header and its Alpha as body.
    public class ListCardComposableTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private (PrefabManager Layers, ListCardComposable View) Show(int count)
        {
            var provider = TestServiceProviderFactory.Create();
            var compositions = provider.GetRequiredService<PrefabManager>();
            compositions.AddItem(typeof(Composition));
            var layers = ((Composition)compositions.SelectedItem).LayerManager;
            for (var i = 0; i < count; i++)
                layers.AddItem(typeof(Layer));

            var view = new ListCardComposable { ItemType = typeof(Layer), AddCaption = "Add Layer", DataContext = layers };
            windows.Add(new Window { Content = view, Width = 400, Height = 600 }).Show();
            Dispatcher.UIThread.RunJobs();
            return (layers, view);
        }

        private static List<HeaderedContentControl> Cards(ListCardComposable view) =>
            view.GetVisualDescendants().OfType<HeaderedContentControl>().ToList();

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

            var theme = (ControlTheme)Application.Current!.FindResource("HeaderedContentControlCard")!;
            Assert.Same(theme, Cards(view).Single().Theme);
        }

        [AvaloniaFact]
        public void Show_TheHeaderOfEachCard_IsARowComposableBoundToItsLayer()
        {
            var (layers, view) = Show(3);

            var rows = Cards(view).Select(card => card.Header).ToList();

            Assert.All(rows, row => Assert.IsType<RowComposable>(row));
            Assert.Equal(layers.ManagerData.Items.Cast<object>(), rows.Select(row => ((RowComposable)row!).DataContext));
        }

        [AvaloniaFact]
        public void Show_AListWithAnIcon_GivesEachCardHeaderTheKeyAndTheBrush()
        {
            var (_, view) = Show(2);
            var brush = new SolidColorBrush(Colors.Orange);

            view.IconKey = "LayerScene";
            view.IconBrush = brush;
            Dispatcher.UIThread.RunJobs();

            var rows = Cards(view).Select(card => (RowComposable)card.Header!).ToList();
            Assert.All(rows, row => Assert.Equal("LayerScene", row.IconKey));
            Assert.All(rows, row => Assert.Same(brush, row.IconBrush));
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

            Assert.Equal("Add Layer", button.Content);
            button.Command!.Execute(button.CommandParameter);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(2, layers.ManagerData.Items.Count);
            Assert.IsType<Layer>(layers.ManagerData.Items[1]);
            Assert.Equal(2, Cards(view).Count);
        }
    }
}
