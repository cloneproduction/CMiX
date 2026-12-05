using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Entity = CMiX.Core.Compositing.Entity;
using Layer = CMiX.Core.Compositing.Layer;
using Blur = CMiX.Core.Texturing.Filters.Blur;
using CMiX.Core.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Controls;
using CMiX.Studio.Avalonia.Views.Controls.Composable;
using CMiX.Studio.Avalonia.Views;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The filters, solo, mask and visibility toggles of an item, on their squares.
    public class TogglesComposableTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static object Create(Type type) =>
            TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(type);

        private TogglesComposable Show(object? item)
        {
            var toggles = new TogglesComposable { DataContext = item };
            var window = windows.Add(new Window { Width = 300, Height = 100 });
            window.Content = toggles;
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return toggles;
        }

        private static List<Border> Slots(TogglesComposable toggles) =>
            toggles.GetVisualDescendants().OfType<Border>().Where(border => border.Classes.Contains("slot") && border.IsEffectivelyVisible).ToList();

        private static ToggleButton? Visible(Border slot) =>
            slot.GetVisualDescendants().OfType<ToggleButton>().SingleOrDefault(button => button.IsEffectivelyVisible);

        private static ToggleButton ToggleWithTheme(TogglesComposable toggles, string themeKey) =>
            toggles.GetVisualDescendants().OfType<ToggleButton>()
                .Single(button => button.IsEffectivelyVisible && ReferenceEquals(button.Theme, Application.Current!.FindResource(themeKey)));

        private static Layer LayerWithAFilter()
        {
            var layer = (Layer)Create(typeof(Layer));
            layer.TextureModifierManager.AddItem(typeof(Blur));
            return layer;
        }

        [AvaloniaFact]
        public void Show_ALayerRowWithAFilter_HasAFiltersASoloAMaskAndAVisibilityToggleWithNoFill()
        {
            var slots = Slots(Show(LayerWithAFilter()));

            Assert.Equal(4, slots.Count);
            Assert.Same(Application.Current!.FindResource("ToggleButtonFilters"), Visible(slots[0])!.Theme);
            Assert.Same(Application.Current!.FindResource("ToggleButtonSolo"), Visible(slots[1])!.Theme);
            Assert.Same(Application.Current!.FindResource("ToggleButtonMask"), Visible(slots[2])!.Theme);
            Assert.Same(Application.Current!.FindResource("ToggleButtonVisibility"), Visible(slots[3])!.Theme);
            Assert.All(slots, slot => Assert.Equal(global::Avalonia.Media.Colors.Transparent, ((ISolidColorBrush)slot.Background!).Color));
        }

        [AvaloniaFact]
        public void Show_ALayerWithNoFilter_KeepsAnEmptyFiltersSlotOfTheSlotSize()
        {
            var slots = Slots(Show(Create(typeof(Layer))));
            var size = Convert.ToDouble(Application.Current!.FindResource("ControlHeightXS"));

            Assert.Equal(4, slots.Count);
            Assert.Null(Visible(slots[0]));
            Assert.Equal(size, slots[0].Bounds.Width, 3);
            Assert.NotNull(Visible(slots[1]));
        }

        [AvaloniaFact]
        public void AddItem_TheFirstFilter_ShowsTheFiltersToggle()
        {
            var layer = (Layer)Create(typeof(Layer));
            var toggles = Show(layer);

            layer.TextureModifierManager.AddItem(typeof(Blur));
            Dispatcher.UIThread.RunJobs();

            Assert.Same(Application.Current!.FindResource("ToggleButtonFilters"), Visible(Slots(toggles)[0])!.Theme);
        }

        [AvaloniaFact]
        public void Show_AnEntity_HasASoloAndAVisibilityToggleAndEmptyFiltersAndMaskSlots()
        {
            var slots = Slots(Show(Create(typeof(Entity))));

            Assert.Equal(4, slots.Count);
            Assert.Null(Visible(slots[0]));
            Assert.NotNull(Visible(slots[1]));
            Assert.Null(Visible(slots[2]));
            Assert.NotNull(Visible(slots[3]));
        }

        [AvaloniaFact]
        public void Show_AnEntityOnACard_HidesTheEmptyFiltersAndMaskSlots()
        {
            var toggles = new TogglesComposable { DataContext = Create(typeof(Entity)) };
            toggles.Classes.Add("card");
            windows.Add(new Window { Width = 300, Height = 100, Content = toggles }).Show();
            Dispatcher.UIThread.RunJobs();

            var slots = Slots(toggles);

            Assert.Equal(2, slots.Count);
            Assert.Same(Application.Current!.FindResource("ToggleButtonSolo"), Visible(slots[0])!.Theme);
            Assert.Same(Application.Current!.FindResource("ToggleButtonVisibility"), Visible(slots[1])!.Theme);
        }

        [AvaloniaFact]
        public void Show_ALayerWithAFilterOnACard_KeepsTheFourSlots()
        {
            var toggles = new TogglesComposable { DataContext = LayerWithAFilter() };
            toggles.Classes.Add("card");
            windows.Add(new Window { Width = 300, Height = 100, Content = toggles }).Show();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(4, Slots(toggles).Count);
        }

        [AvaloniaFact]
        public void Show_AGroup_HasFourEmptySlots()
        {
            var slots = Slots(Show(null));

            Assert.Equal(4, slots.Count);
            Assert.All(slots, slot => Assert.Null(Visible(slot)));
        }

        [AvaloniaFact]
        public void FiltersToggle_Toggles_TheHiddenValueOfTheFilters()
        {
            var layer = LayerWithAFilter();
            var toggle = ToggleWithTheme(Show(layer), "ToggleButtonFilters");
            var before = layer.TextureModifierManager.Hidden.Value;

            toggle.IsChecked = !before;

            Assert.Equal(!before, layer.TextureModifierManager.Hidden.Value);
        }

        [AvaloniaFact]
        public void VisibilityToggle_Toggles_TheVisibilityValue()
        {
            var layer = (Layer)Create(typeof(Layer));
            var toggle = ToggleWithTheme(Show(layer), "ToggleButtonVisibility");
            var before = layer.PrefabService.Visibility.Value;

            toggle.IsChecked = !before;

            Assert.Equal(!before, layer.PrefabService.Visibility.Value);
        }

        [AvaloniaFact]
        public void SoloToggle_Toggles_TheSoloValue()
        {
            var layer = (Layer)Create(typeof(Layer));
            var toggle = ToggleWithTheme(Show(layer), "ToggleButtonSolo");
            var before = layer.PrefabService.Solo.Value;

            toggle.IsChecked = !before;

            Assert.Equal(!before, layer.PrefabService.Solo.Value);
        }

        [AvaloniaFact]
        public void MaskToggle_Toggles_TheMaskValue()
        {
            var layer = (Layer)Create(typeof(Layer));
            var toggle = ToggleWithTheme(Show(layer), "ToggleButtonMask");
            var before = layer.Mask.IsMask.Value;

            toggle.IsChecked = !before;

            Assert.Equal(!before, layer.Mask.IsMask.Value);
        }

        [AvaloniaFact]
        public void Slots_OfALayer_MeasureControlHeightXS()
        {
            var toggles = Show(LayerWithAFilter());
            var slots = Slots(toggles);
            var size = Convert.ToDouble(Application.Current!.FindResource("ControlHeightXS"));

            Assert.Equal(4, slots.Count);
            Assert.All(slots, slot =>
            {
                Assert.Equal(size, slot.Bounds.Width, 3);
                Assert.Equal(size, slot.Bounds.Height, 3);
                Assert.Equal(Colors.Transparent, ((ISolidColorBrush)slot.Background!).Color);
            });
            var filters = ToggleWithTheme(toggles, "ToggleButtonFilters");
            var solo = ToggleWithTheme(toggles, "ToggleButtonSolo");
            var mask = ToggleWithTheme(toggles, "ToggleButtonMask");
            var visibility = ToggleWithTheme(toggles, "ToggleButtonVisibility");
            Assert.True(filters.TranslatePoint(new Point(filters.Bounds.Width, 0), toggles)!.Value.X <= solo.TranslatePoint(new Point(0, 0), toggles)!.Value.X);
            Assert.True(solo.TranslatePoint(new Point(solo.Bounds.Width, 0), toggles)!.Value.X <= mask.TranslatePoint(new Point(0, 0), toggles)!.Value.X);
            Assert.True(mask.TranslatePoint(new Point(mask.Bounds.Width, 0), toggles)!.Value.X <= visibility.TranslatePoint(new Point(0, 0), toggles)!.Value.X);
        }

        [AvaloniaFact]
        public void Show_TheRowOfALayer_PutsTheVisibilityAtTheFarRightAndTheMaskLeftOfIt()
        {
            var row = new RowComposable { DataContext = Create(typeof(Layer)) };
            var window = windows.Add(new Window { Content = row, Width = 400, Height = 60 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var toggles = row.GetVisualDescendants().OfType<ToggleButton>().Where(toggle => toggle.IsEffectivelyVisible).ToList();
            var visibility = toggles.Single(toggle => ReferenceEquals(toggle.Theme, Application.Current!.FindResource("ToggleButtonVisibility")));
            var mask = toggles.Single(toggle => ReferenceEquals(toggle.Theme, Application.Current!.FindResource("ToggleButtonMask")));

            Assert.Equal(3, toggles.Count);
            Assert.True(mask.TranslatePoint(new Point(mask.Bounds.Width, 0), window)!.Value.X <= visibility.TranslatePoint(new Point(0, 0), window)!.Value.X);
        }
    }
}
