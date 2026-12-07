using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Controls.Layer;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Color = Avalonia.Media.Color;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Controls.Parts;

namespace CMiX.Studio.Avalonia.Tests
{
    // The panels look the same everywhere: the expanders of the assets are the expanders of the entities, a panel inside a panel is
    // one step brighter, and the blend of a filter is closed when the filter appears. The switch in the header of a panel that turns
    // the panel on is the box of the captioned toggle, without the caption.
    public class ExpanderLookTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static Color Header(Expander expander) =>
            ((ISolidColorBrush)expander.GetVisualDescendants().OfType<Border>().First(border => border.Name == "mainBorder").Background!).Color;

        private static double Brightness(Color color) => color.R + color.G + color.B;

        private static ExpanderIndented ExpanderWith(Control view, string header) =>
            view.GetVisualDescendants().OfType<ExpanderIndented>().First(expander => Equals(expander.Header, header));

        [AvaloniaFact]
        public void Show_TheAssetPanel_HasTheOpenExpandersOfTheOtherPanels()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            TestServiceProviderFactory.ShowChoice(viewModel, CMiX.Studio.Avalonia.ViewModels.PanelChoice.Assets, PanelSidePosition.Right);
            TestServiceProviderFactory.Pump();
            var assets = window.GetVisualDescendants().OfType<AssetManager>().Single();

            var expanders = assets.GetVisualDescendants().OfType<Expander>().ToList();

            Assert.Equal(new[] { "Images", "Videos", "Geometries", "Image Sequences" }, expanders.Select(expander => expander.Header));
            Assert.All(expanders, expander => Assert.IsType<ExpanderIndented>(expander));
            Assert.All(expanders, expander => Assert.True(expander.IsExpanded));
        }

        [AvaloniaFact]
        public void Show_TheAssetExpanders_HaveTheLookOfTheEntityExpanders()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            var provider = TestServiceProviderFactory.Create();
            var entity = (Entity)provider.GetRequiredService<ControlFactory>().Create(typeof(Entity));
            var entityView = new PanelEntity { DataContext = entity };
            windows.Add(new Window { Content = entityView, Width = 500, Height = 1600 }).Show();
            Dispatcher.UIThread.RunJobs();
            var transform = ExpanderWith(entityView, "Transform");

            TestServiceProviderFactory.ShowChoice(viewModel, CMiX.Studio.Avalonia.ViewModels.PanelChoice.Assets, PanelSidePosition.Right);
            TestServiceProviderFactory.Pump();
            var images = ExpanderWith(window.GetVisualDescendants().OfType<AssetManager>().Single(), "Images");

            Assert.Same(transform.Theme, images.Theme);
            Assert.Equal(Header(transform), Header(images));
            Assert.Equal(transform.GetVisualDescendants().OfType<ToggleButton>().First().Bounds.Height, images.GetVisualDescendants().OfType<ToggleButton>().First().Bounds.Height);
        }

        [AvaloniaFact]
        public void Show_TheHeaderOfAnEntityPanel_IsAnEntryOfTheMediumHeight()
        {
            var provider = TestServiceProviderFactory.Create();
            var entity = (Entity)provider.GetRequiredService<ControlFactory>().Create(typeof(Entity));
            var view = new PanelEntity { DataContext = entity };
            windows.Add(new Window { Content = view, Width = 500, Height = 1600 }).Show();
            Dispatcher.UIThread.RunJobs();

            var header = ExpanderWith(view, "Transform").GetVisualDescendants().OfType<Border>().First(border => border.Name == "mainBorder");

            Assert.Equal((double)Application.Current!.FindResource("ControlHeightMD")!, header.Bounds.Height);
        }

        [AvaloniaFact]
        public void Show_APanelInsideAPanel_IsOneStepBrighterThanItsParent()
        {
            var provider = TestServiceProviderFactory.Create();
            var entity = (Entity)provider.GetRequiredService<ControlFactory>().Create(typeof(Entity));
            var view = new PanelEntity { DataContext = entity };
            windows.Add(new Window { Content = view, Width = 500, Height = 2000 }).Show();
            Dispatcher.UIThread.RunJobs();

            var geometry = Header(ExpanderWith(view, "Geometry"));
            var fx = Header(ExpanderWith(view, "Geometry FX"));
            var displacement = Header(ExpanderWith(view, "Displacement"));

            Assert.True(Brightness(fx) > Brightness(geometry), "Geometry FX is not brighter than Geometry.");
            Assert.True(Brightness(displacement) > Brightness(geometry), "Displacement is not brighter than Geometry.");
            Assert.Equal(fx, displacement);
        }

        [AvaloniaFact]
        public void Show_TheCardsOfALayer_AreSpacingItemApart()
        {
            var provider = TestServiceProviderFactory.Create();
            var layer = (CMiX.Core.Compositing.Layer)provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Compositing.Layer));
            var view = new TabLayerPostFX { DataContext = layer };
            windows.Add(new Window { Content = view, Width = 500, Height = 1600 }).Show();
            Dispatcher.UIThread.RunJobs();

            var filters = ExpanderWith(view, "Texture Filters");
            var modifiers = ExpanderWith(view, "Modifiers");

            var filtersBottom = filters.TranslatePoint(new Point(0, filters.Bounds.Height), view)!.Value.Y;
            var modifiersTop = modifiers.TranslatePoint(new Point(0, 0), view)!.Value.Y;

            Assert.Equal((double)view.FindResource("SpacingItem")!, modifiersTop - filtersBottom);
        }

        // Every view of a filter, by the name that it shares with its filter class.
        public static TheoryData<string> EveryFilterView()
        {
            var names = new TheoryData<string>();
            foreach (var type in typeof(Views.Panels.PanelFilter).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(Views.Panels.PanelFilter))))
                names.Add(type.Name);
            return names;
        }

        [AvaloniaTheory]
        [MemberData(nameof(EveryFilterView))]
        public void Show_EveryFilter_PutsTheGapOfTheSectionsAboveTheBlend(string filter)
        {
            var provider = TestServiceProviderFactory.Create();
            var view = (Control)Activator.CreateInstance(typeof(Views.Panels.PanelFilter).Assembly.GetType("CMiX.Studio.Avalonia.Views." + filter)!)!;
            view.DataContext = provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Texturing.Filters.Blur).Assembly.GetType("CMiX.Core.Texturing.Filters." + filter)!);
            windows.Add(new Window { Content = view, Width = 500, Height = 2000 }).Show();
            Dispatcher.UIThread.RunJobs();

            var blend = view.GetVisualDescendants().OfType<ExpanderIndented>().First(expander => Equals(expander.Header, "Blend"));
            var sections = blend.FindAncestorOfType<StackPanelSections>()!;
            // The preset selector is the first child and the Header is the last. The content is just before the Header.
            var content = (Control)sections.Children[^2];
            var contentBottom = content.TranslatePoint(new Point(0, content.Bounds.Height), view)!.Value.Y;
            var blendTop = blend.TranslatePoint(new Point(0, 0), view)!.Value.Y;

            Assert.Equal((double)view.FindResource("SpacingMD")!, blendTop - contentBottom, 3);
        }

        public static TheoryData<string> FiltersWithSections => new() { "Blur", "Kuwahara", "Threshold", "GradientMap", "Mosaic", "Wave", "Lens", "CartesianToPolar", "ColorGrading", "Displace", "Kaleidoscope", "Edge", "SetAlpha", "ShiftRGB", "LEDPanel", "Shadow", "Ascii", "Keying", "ToneMapping", "ToneMappingChannel", "ToneMappingDrago", "ToneMappingFilmicU2", "PhotoFilm", "Lomograph", "SiftHSV", "ColorMatrix", "Scanline", "TransformColorChannel", "Tunnels", "Droste", "CRT", "Spread", "BlurNoise", "Motion", "Convolution", "Sharpen", "NormalMap", "Emboss", "Metallica", "Cartoon" };

        private static Control CreateFilterView(string filter) => filter switch
        {
            "Blur" => new Views.Blur(),
            "Kuwahara" => new Views.Kuwahara(),
            "GradientMap" => new Views.GradientMap(),
            "Mosaic" => new Views.Mosaic(),
            "Wave" => new Views.Wave(),
            "Lens" => new Views.Lens(),
            "CartesianToPolar" => new Views.CartesianToPolar(),
            "ColorGrading" => new Views.ColorGrading(),
            "Displace" => new Views.Displace(),
            "SetAlpha" => new Views.SetAlpha(),
            "Ascii" => new Views.Ascii(),
            "ShiftRGB" => new Views.ShiftRGB(),
            "LEDPanel" => new Views.LEDPanel(),
            "Shadow" => new Views.Shadow(),
            "Keying" => new Views.Keying(),
            "ToneMapping" => new Views.ToneMapping(),
            "ToneMappingChannel" => new Views.ToneMappingChannel(),
            "ToneMappingDrago" => new Views.ToneMappingDrago(),
            "ToneMappingFilmicU2" => new Views.ToneMappingFilmicU2(),
            "PhotoFilm" => new Views.PhotoFilm(),
            "Lomograph" => new Views.Lomograph(),
            "SiftHSV" => new Views.SiftHSV(),
            "ColorMatrix" => new Views.ColorMatrix(),
            "Scanline" => new Views.Scanline(),
            "TransformColorChannel" => new Views.TransformColorChannel(),
            "Tunnels" => new Views.Tunnels(),
            "Droste" => new Views.Droste(),
            "CRT" => new Views.CRT(),
            "Spread" => new Views.Spread(),
            "BlurNoise" => new Views.BlurNoise(),
            "Motion" => new Views.Motion(),
            "Convolution" => new Views.Convolution(),
            "Sharpen" => new Views.Sharpen(),
            "NormalMap" => new Views.NormalMap(),
            "Emboss" => new Views.Emboss(),
            "Metallica" => new Views.Metallica(),
            "Cartoon" => new Views.Cartoon(),
            "Kaleidoscope" => new Views.Kaleidoscope(),
            "Edge" => new Views.Edge(),
            _ => new Views.Threshold()
        };

        private static Type FilterType(string filter) => filter switch
        {
            "Blur" => typeof(CMiX.Core.Texturing.Filters.Blur),
            "Kuwahara" => typeof(CMiX.Core.Texturing.Filters.Kuwahara),
            "GradientMap" => typeof(CMiX.Core.Texturing.Filters.GradientMap),
            "Mosaic" => typeof(CMiX.Core.Texturing.Filters.Mosaic),
            "Wave" => typeof(CMiX.Core.Texturing.Filters.Wave),
            "Lens" => typeof(CMiX.Core.Texturing.Filters.Lens),
            "CartesianToPolar" => typeof(CMiX.Core.Texturing.Filters.CartesianToPolar),
            "ColorGrading" => typeof(CMiX.Core.Texturing.Filters.ColorGrading),
            "Displace" => typeof(CMiX.Core.Texturing.Filters.Displace),
            "SetAlpha" => typeof(CMiX.Core.Texturing.Filters.SetAlpha),
            "Ascii" => typeof(CMiX.Core.Texturing.Filters.Ascii),
            "ShiftRGB" => typeof(CMiX.Core.Texturing.Filters.ShiftRGB),
            "LEDPanel" => typeof(CMiX.Core.Texturing.Filters.LEDPanel),
            "Shadow" => typeof(CMiX.Core.Texturing.Filters.Shadow),
            "Keying" => typeof(CMiX.Core.Texturing.Filters.Keying),
            "ToneMapping" => typeof(CMiX.Core.Texturing.Filters.ToneMapping),
            "ToneMappingChannel" => typeof(CMiX.Core.Texturing.Filters.ToneMappingChannel),
            "ToneMappingDrago" => typeof(CMiX.Core.Texturing.Filters.ToneMappingDrago),
            "ToneMappingFilmicU2" => typeof(CMiX.Core.Texturing.Filters.ToneMappingFilmicU2),
            "PhotoFilm" => typeof(CMiX.Core.Texturing.Filters.PhotoFilm),
            "Lomograph" => typeof(CMiX.Core.Texturing.Filters.Lomograph),
            "SiftHSV" => typeof(CMiX.Core.Texturing.Filters.SiftHSV),
            "ColorMatrix" => typeof(CMiX.Core.Texturing.Filters.ColorMatrix),
            "Scanline" => typeof(CMiX.Core.Texturing.Filters.Scanline),
            "TransformColorChannel" => typeof(CMiX.Core.Texturing.Filters.TransformColorChannel),
            "Tunnels" => typeof(CMiX.Core.Texturing.Filters.Tunnels),
            "Droste" => typeof(CMiX.Core.Texturing.Filters.Droste),
            "CRT" => typeof(CMiX.Core.Texturing.Filters.CRT),
            "Spread" => typeof(CMiX.Core.Texturing.Filters.Spread),
            "BlurNoise" => typeof(CMiX.Core.Texturing.Filters.BlurNoise),
            "Motion" => typeof(CMiX.Core.Texturing.Filters.Motion),
            "Convolution" => typeof(CMiX.Core.Texturing.Filters.Convolution),
            "Sharpen" => typeof(CMiX.Core.Texturing.Filters.Sharpen),
            "NormalMap" => typeof(CMiX.Core.Texturing.Filters.NormalMap),
            "Emboss" => typeof(CMiX.Core.Texturing.Filters.Emboss),
            "Metallica" => typeof(CMiX.Core.Texturing.Filters.Metallica),
            "Cartoon" => typeof(CMiX.Core.Texturing.Filters.Cartoon),
            "Kaleidoscope" => typeof(CMiX.Core.Texturing.Filters.Kaleidoscope),
            "Edge" => typeof(CMiX.Core.Texturing.Filters.Edge),
            _ => typeof(CMiX.Core.Texturing.Filters.Threshold)
        };

        [AvaloniaTheory]
        [MemberData(nameof(FiltersWithSections))]
        public void Show_AFilter_ClosesEverySection(string filter)
        {
            var provider = TestServiceProviderFactory.Create();
            var view = CreateFilterView(filter);
            view.DataContext = provider.GetRequiredService<ControlFactory>().Create(FilterType(filter));
            windows.Add(new Window { Content = view, Width = 500, Height = 800 }).Show();
            Dispatcher.UIThread.RunJobs();

            var sections = view.GetVisualDescendants().OfType<ExpanderIndented>().ToList();
            Assert.NotEmpty(sections);
            Assert.All(sections, expander => Assert.False(expander.IsExpanded, "Open section: " + expander.Header));
        }

        [AvaloniaFact]
        public void Select_EveryKindOfNode_ShowsOnlyOpenExpandersOutsideTheFilters()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            viewModel.Project.CompositionManager.AddItem(typeof(CMiX.Core.Compositing.Composition));
            var composition = (CMiX.Core.Compositing.Composition)viewModel.Project.CompositionManager.ManagerData.Items[0];
            composition.LayerManager.AddItem(typeof(CMiX.Core.Compositing.Layer));
            var layer = (CMiX.Core.Compositing.Layer)composition.LayerManager.ManagerData.Items[0];
            layer.ModelEntityManager.AddItem(typeof(CMiX.Core.Compositing.Entity));
            layer.ModelEntityManager.AddItem(typeof(CMiX.Core.Compositing.FullscreenQuad));
            layer.ModelEntityManager.AddItem(typeof(CMiX.Core.Compositing.TextEntity));
            layer.CameraManager.AddItem(typeof(CMiX.Core.Rendering.Cameras.Camera));
            layer.LightManager.AddItem(typeof(CMiX.Core.Rendering.Lights.LightEntity));
            layer.TextureModifierManager.AddItem(typeof(CMiX.Core.Texturing.Filters.Blur));
            TestServiceProviderFactory.Pump();
            TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
            TestServiceProviderFactory.Pump();
            TestServiceProviderFactory.ShowChoice(window, CMiX.Studio.Avalonia.ViewModels.PanelChoice.Inspector, PanelSidePosition.Right);
            var inspector = window.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Panels.PanelInspector>().Single();

            foreach (var node in viewModel.ProjectTree.VisibleNodes().ToList())
            {
                viewModel.ProjectTree.SelectedNode = node;
                TestServiceProviderFactory.Pump();

                var closed = inspector.GetVisualDescendants().OfType<Expander>()
                    .Where(expander => expander.IsEffectivelyVisible && !expander.IsExpanded && expander.FindAncestorOfType<Views.Panels.PanelFilter>() == null)
                    .ToList();
                Assert.True(closed.Count == 0, node.Header + " has a closed expander.");
            }
        }

        public static TheoryData<string> PanelsWithAToggle => new() { "AmbientOcclusion", "LocalReflection", "PanelFilter" };

        private static Control Create(string panel) => panel switch
        {
            "AmbientOcclusion" => new Views.AmbientOcclusion(),
            "LocalReflection" => new Views.LocalReflection(),
            _ => new Views.Panels.PanelFilter()
        };

        [AvaloniaTheory]
        [MemberData(nameof(PanelsWithAToggle))]
        public void Show_TheHeaderToggleOfAPanel_SitsInTheTogglesSlot(string panel)
        {
            var view = Create(panel);
            windows.Add(new Window { Content = view, Width = 400, Height = 400 }).Show();
            Dispatcher.UIThread.RunJobs();

            var expander = view.GetVisualDescendants().OfType<ExpanderIndented>().First();
            var eye = expander.GetVisualDescendants().OfType<ToggleButtonCMiX>().First();
            var eyeEnd = eye.TranslatePoint(new Point(eye.Bounds.Width, 0), expander)!.Value.X;

            Assert.Equal("PART_Toggles", eye.FindAncestorOfType<global::Avalonia.Controls.Presenters.ContentPresenter>()!.Name);
            Assert.Equal((double)Application.Current!.FindResource("SpacingIcons")!, expander.Bounds.Width - eyeEnd, 3);
        }

        [AvaloniaTheory]
        [MemberData(nameof(PanelsWithAToggle))]
        public void Show_TheHeaderToggleOfAPanel_IsTheEye(string panel)
        {
            var view = Create(panel);
            windows.Add(new Window { Content = view, Width = 400, Height = 400 }).Show();
            Dispatcher.UIThread.RunJobs();

            var toggle = view.GetVisualDescendants().OfType<ToggleButtonCMiX>().First();
            toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Visible", toggle.GetVisualDescendants().OfType<AppIcon>().Single().IconKey);

            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("NotVisible", toggle.GetVisualDescendants().OfType<AppIcon>().Single().IconKey);
        }
    }
}
