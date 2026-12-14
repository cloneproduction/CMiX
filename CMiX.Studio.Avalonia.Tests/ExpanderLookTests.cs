using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.Studio.Avalonia.Views.Entities;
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

        private static Color Body(Expander expander) =>
            ((ISolidColorBrush)expander.GetVisualDescendants().OfType<Border>().First(border => border.Name == "contentBackground").Background!).Color;

        private static double Brightness(Color color) => color.R + color.G + color.B;

        private static ExpanderIndented ExpanderWith(Control view, string header) =>
            view.GetVisualDescendants().OfType<ExpanderIndented>().First(expander => Equals(expander.Header, header));

        [AvaloniaFact]
        public void Show_TheAssetPanel_HasTheOpenExpandersOfTheOtherPanels()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            TestServiceProviderFactory.ShowChoice(viewModel, CMiX.Studio.Avalonia.Areas.PanelChoice.Assets, PanelSidePosition.Right);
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

            TestServiceProviderFactory.ShowChoice(viewModel, CMiX.Studio.Avalonia.Areas.PanelChoice.Assets, PanelSidePosition.Right);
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

            var geometry = Body(ExpanderWith(view, "Geometry"));
            var fx = Body(ExpanderWith(view, "Geometry FX"));
            var displacement = Body(ExpanderWith(view, "Displacement"));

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

            var filters = ExpanderWith(view, "Filters");
            var modifiers = ExpanderWith(view, "Modifiers");

            var filtersBottom = filters.TranslatePoint(new Point(0, filters.Bounds.Height), view)!.Value.Y;
            var modifiersTop = modifiers.TranslatePoint(new Point(0, 0), view)!.Value.Y;

            Assert.Equal((double)view.FindResource("SpacingItem")!, modifiersTop - filtersBottom);
        }

        // Every view of a filter, by the name that it shares with its filter class.
        public static TheoryData<string> EveryFilterView()
        {
            var names = new TheoryData<string>();
            foreach (var type in typeof(CMiX.Studio.Avalonia.Views.Texturing.PanelFilter).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(CMiX.Studio.Avalonia.Views.Texturing.PanelFilter))))
                names.Add(type.Name);
            return names;
        }

        private Control ShowFilterView(string filter, double height)
        {
            var provider = TestServiceProviderFactory.Create();
            var view = (Control)Activator.CreateInstance(typeof(CMiX.Studio.Avalonia.Views.Texturing.PanelFilter).Assembly.GetType("CMiX.Studio.Avalonia.Views." + filter)!)!;
            view.DataContext = provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Texturing.Filters.Blur).Assembly.GetType("CMiX.Core.Texturing.Filters." + filter)!);
            windows.Add(new Window { Content = view, Width = 500, Height = height }).Show();
            Dispatcher.UIThread.RunJobs();
            return view;
        }

        // The sections of a filter view: every expander other than the Blend and the Transform of PanelFilter.
        private static List<ExpanderIndented> Sections(Control view) =>
            view.GetVisualDescendants().OfType<ExpanderIndented>()
                .Where(expander => !Equals(expander.Header, "Blend") && !Equals(expander.Header, "Transform"))
                .ToList();

        [AvaloniaTheory]
        [InlineData("TransformTexture", false, 1)]
        [InlineData("Blur", true, 0)]
        public void Show_AFilter_ShowsTheTransformOfPanelFilterOnlyWhenItHasNoOwnTransform(string filter, bool shows, int samplersOnTheCard)
        {
            var view = ShowFilterView(filter, 2000);

            var transform = view.GetLogicalDescendants().OfType<ExpanderIndented>().Single(expander => Equals(expander.Header, "Transform"));
            Assert.Equal(shows, transform.IsVisible);
            // A card with no Transform shows the sampler on the card itself.
            Assert.Equal(samplersOnTheCard, view.GetLogicalDescendants().OfType<CMiX.Studio.Avalonia.Views.SamplerState>().Count(sampler => sampler.FindLogicalAncestorOfType<ExpanderIndented>() != transform));
        }

        [AvaloniaTheory]
        [MemberData(nameof(EveryFilterView))]
        public void Show_EveryFilter_PutsTheGapOfTheSectionsAboveTheBlend(string filter)
        {
            var view = ShowFilterView(filter, 2000);

            var blend = view.GetVisualDescendants().OfType<ExpanderIndented>().First(expander => Equals(expander.Header, "Blend"));
            // The Header is a StackPanelSections in the StackPanelSections of the filter.
            var sections = blend.FindAncestorOfType<StackPanelSections>()!.FindAncestorOfType<StackPanelSections>()!;
            // The preset selector is the first child and the Header is the last. The content is just before the Header.
            var content = (Control)sections.Children[^2];
            var contentBottom = content.TranslatePoint(new Point(0, content.Bounds.Height), view)!.Value.Y;
            var blendTop = blend.TranslatePoint(new Point(0, 0), view)!.Value.Y;
            // A section above the Blend is SpacingItem apart, as two sections next to each other. A row is SpacingMD apart.
            var shown = ((ContentPresenter)content).Child as Panel;
            var gapKey = "SpacingMD";
            if (shown?.Children.LastOrDefault(child => child.IsVisible) is ExpanderIndented)
                gapKey = "SpacingItem";

            Assert.Equal((double)view.FindResource(gapKey)!, blendTop - contentBottom, 3);
        }

        [AvaloniaTheory]
        [MemberData(nameof(EveryFilterView))]
        public void Show_AFilter_ClosesEverySection(string filter)
        {
            var view = ShowFilterView(filter, 800);
            if (Sections(view).Count == 0)
                return;

            var expanders = view.GetVisualDescendants().OfType<ExpanderIndented>().ToList();
            Assert.All(expanders, expander => Assert.False(expander.IsExpanded, "Open section: " + expander.Header));
        }

        [AvaloniaFact]
        public void Show_EveryFilterView_FindsAtLeastTheThirtyThreeViewsWithASection()
        {
            var count = EveryFilterView().Cast<object[]>().Count(row => Sections(ShowFilterView((string)row[0], 800)).Count > 0);

            Assert.True(count >= 33, $"Only {count} filter views have a section.");
        }

        [AvaloniaFact]
        public void Inspect_EveryKindOfNode_ShowsOnlyOpenExpandersOutsideTheFilters()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            viewModel.Project.CompositionManager.AddItem(typeof(CMiX.Core.Compositing.Composition));
            var composition = (CMiX.Core.Compositing.Composition)viewModel.Project.CompositionManager.ManagerData.Items[0];
            composition.LayerManager.AddItem(typeof(CMiX.Core.Compositing.Layer));
            var layer = (CMiX.Core.Compositing.Layer)composition.LayerManager.ManagerData.Items[0];
            layer.ModelEntityManager.AddItem(typeof(CMiX.Core.Entities.Entity));
            layer.ModelEntityManager.AddItem(typeof(CMiX.Core.Entities.FullscreenQuad));
            layer.ModelEntityManager.AddItem(typeof(CMiX.Core.Entities.TextEntity));
            layer.CameraManager.AddItem(typeof(CMiX.Core.Rendering.Cameras.Camera));
            layer.LightManager.AddItem(typeof(CMiX.Core.Rendering.Lights.LightEntity));
            layer.TextureModifierManager.AddItem(typeof(CMiX.Core.Texturing.Filters.Blur));
            TestServiceProviderFactory.Pump();
            TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
            TestServiceProviderFactory.Pump();
            TestServiceProviderFactory.ShowChoice(window, CMiX.Studio.Avalonia.Areas.PanelChoice.Inspector, PanelSidePosition.Right);
            var inspector = window.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Areas.PanelInspector>().Single();

            var nodesWithSections = 0;
            foreach (var node in viewModel.ProjectTree.VisibleNodes().ToList())
            {
                viewModel.ProjectTree.Inspect(node);
                TestServiceProviderFactory.Pump();

                var sections = inspector.GetVisualDescendants().OfType<Expander>()
                    .Where(expander => expander.IsEffectivelyVisible && expander.FindAncestorOfType<CMiX.Studio.Avalonia.Views.Texturing.PanelFilter>() == null)
                    .ToList();
                if (sections.Count > 0)
                    nodesWithSections++;
                var closed = sections.Where(expander => !expander.IsExpanded).Select(expander => expander.Header).ToList();
                Assert.True(closed.Count == 0, node.Header + " has a closed expander: " + string.Join(", ", closed));
            }

            // The composition, the layer, the three entities, the camera and the light.
            const int kindsWithSections = 7;
            Assert.True(nodesWithSections >= kindsWithSections, $"Only {nodesWithSections} nodes show a section.");
        }

        public static TheoryData<string> PanelsWithAToggle => new() { "AmbientOcclusion", "LocalReflection" };

        private static Control Create(string panel) => panel switch
        {
            "AmbientOcclusion" => new CMiX.Studio.Avalonia.Views.AmbientOcclusion(),
            _ => new CMiX.Studio.Avalonia.Views.LocalReflection()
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
            Assert.Equal((double)Application.Current!.FindResource("SpacingContent")! + (double)Application.Current!.FindResource("SpacingIcons")!, expander.Bounds.Width - eyeEnd, 3);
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
