// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.BaseControls;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Presets;
using CMiX.Studio.Avalonia.Views.Texturing;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing
{
    // A shader source in the texture of a material: the preset, the pins, the Transform, the resolution and the modulators.
    public class PanelSourceTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        // The selected source of a diffuse texture, shown in a window with the context of the Studio.
        private PanelSource Show(Type sourceType)
        {
            var provider = TestServiceProviderFactory.Create();
            var texture = (DiffuseTexture)provider.GetRequiredService<ControlFactory>().Create(typeof(DiffuseTexture));
            texture.TextureManager.AddItem(sourceType);
            var view = new SelectedTexture { DataContext = texture.TextureManager };
            var window = windows.Add(new Window { Content = view, Width = 500, Height = 1600 });
            CMiX.Studio.Avalonia.Views.Windows.WindowContext.SetContext(window, provider.GetRequiredService<CMiX.Studio.Avalonia.Views.Windows.WindowContext>());
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return view.GetVisualDescendants().OfType<PanelSource>().Single();
        }

        // The visible children of the root of the panel, in their order.
        private static List<Control> PartsOf(PanelSource panel) =>
            panel.GetVisualDescendants().OfType<StackPanelSections>().First().Children.Where(child => child.IsVisible).ToList();

        private static ExpanderIndented TransformOf(PanelSource panel) =>
            panel.GetVisualDescendants().OfType<ExpanderIndented>().Single(expander => Equals(expander.Header, "Transform"));

        private static ExpanderIndented ResolutionOf(PanelSource panel) =>
            panel.GetVisualDescendants().OfType<ExpanderIndented>().Single(expander => Equals(expander.Header, "Resolution"));

        [AvaloniaTheory]
        [InlineData(typeof(BubbleNoise))]
        [InlineData(typeof(CheckerBoard))]
        [InlineData(typeof(Gradient))]
        [InlineData(typeof(GradientMesh))]
        [InlineData(typeof(Liquish))]
        [InlineData(typeof(Noise))]
        [InlineData(typeof(Fbm))]
        [InlineData(typeof(Lava))]
        [InlineData(typeof(Voronoi))]
        [InlineData(typeof(Voronoise))]
        [InlineData(typeof(WhiteNoise))]
        [InlineData(typeof(Plasma))]
        [InlineData(typeof(QuasiCrystal))]
        [InlineData(typeof(Electricity))]
        [InlineData(typeof(Pillow))]
        [InlineData(typeof(SolidColor))]
        [InlineData(typeof(Rectangle))]
        [InlineData(typeof(GridPattern))]
        public void Show_AShaderSource_ShowsThePresetThePinsTheTransformTheResolutionAndTheModulatorsInThatOrder(Type sourceType)
        {
            var panel = Show(sourceType);

            var parts = PartsOf(panel);

            Assert.Equal(5, parts.Count);
            Assert.IsType<SelectorPreset>(parts[0]);
            Assert.Same(panel.Content, ((ContentPresenter)parts[1]).Child);
            Assert.Same(TransformOf(panel), parts[2]);
            Assert.Same(ResolutionOf(panel), ((ContentPresenter)parts[3]).Child);
            Assert.IsType<ListModulators>(parts[4]);
        }

        [AvaloniaFact]
        public void Show_ATexCoord_ShowsThePresetTheTransformTheResolutionAndTheModulatorsWithNoPin()
        {
            var panel = Show(typeof(TexCoord));

            var parts = PartsOf(panel);

            Assert.Null(panel.Content);
            Assert.Equal(4, parts.Count);
            Assert.IsType<SelectorPreset>(parts[0]);
            Assert.Same(TransformOf(panel), parts[1]);
            Assert.Same(ResolutionOf(panel), ((ContentPresenter)parts[2]).Child);
            Assert.IsType<ListModulators>(parts[3]);
        }

        private static bool IsPin(PropertyInfo property)
        {
            var type = property.PropertyType;
            if (type == typeof(ModulatableVector2))
                return true;
            if (!type.IsGenericType)
                return false;
            var definition = type.GetGenericTypeDefinition();
            return definition == typeof(ModulatableValue<>) || definition == typeof(GenericValue<>);
        }

        // The source types that are on their uber shader: they declare their pins in the order of the shader.
        [AvaloniaTheory]
        [InlineData(typeof(BubbleNoise))]
        [InlineData(typeof(CheckerBoard))]
        [InlineData(typeof(Gradient))]
        [InlineData(typeof(GradientMesh))]
        [InlineData(typeof(Liquish))]
        [InlineData(typeof(Noise))]
        [InlineData(typeof(Fbm))]
        [InlineData(typeof(Lava))]
        [InlineData(typeof(Voronoi))]
        [InlineData(typeof(Voronoise))]
        [InlineData(typeof(WhiteNoise))]
        [InlineData(typeof(Plasma))]
        [InlineData(typeof(QuasiCrystal))]
        [InlineData(typeof(Electricity))]
        [InlineData(typeof(Pillow))]
        [InlineData(typeof(SolidColor))]
        [InlineData(typeof(Rectangle))]
        [InlineData(typeof(GridPattern))]
        public void Show_AShaderSource_ShowsEveryPinInTheOrderOfTheShader(Type sourceType)
        {
            var panel = Show(sourceType);
            var source = panel.DataContext!;
            var pins = sourceType.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(IsPin)
                .Select(property => property.GetValue(source)!)
                .ToList();

            var shown = ((Control)panel.Content!).GetVisualDescendants().OfType<Control>()
                .Select(control => PinOf(control, pins))
                .Where(pin => pin is not null)
                .Distinct()
                .ToList();

            Assert.Equal(pins, shown);
        }

        // The pin that a control edits: its data context, or the value whose Reset it runs, as a list of an enum.
        private static object? PinOf(Control control, List<object> pins)
        {
            if (control.DataContext is not null && pins.Contains(control.DataContext))
                return control.DataContext;
            var reset = control.GetType().GetProperty("ResetCommand")?.GetValue(control);
            if (reset is null)
                return null;
            return pins.FirstOrDefault(pin => ReferenceEquals(pin.GetType().GetProperty("ResetCommand")?.GetValue(pin), reset));
        }

        [AvaloniaFact]
        public void Show_AVoronoi_ListsEveryValueOfItsEnums()
        {
            var panel = Show(typeof(Voronoi));
            var source = (Voronoi)panel.DataContext!;
            var lists = panel.GetVisualDescendants().OfType<CMiX.UI.Controls.Choices.ListBoxCaptioned>().ToList();

            var metric = lists.Single(list => ReferenceEquals(list.ResetCommand, source.Metric.ResetCommand));
            var kind = lists.Single(list => ReferenceEquals(list.ResetCommand, source.Kind.ResetCommand));

            Assert.Equal(Enum.GetValues<CMiX.Shaders.VoronoiMetric>(), metric.ItemsSource!.Cast<CMiX.Shaders.VoronoiMetric>());
            Assert.Equal(Enum.GetValues<CMiX.Shaders.VoronoiOutput>(), kind.ItemsSource!.Cast<CMiX.Shaders.VoronoiOutput>());
        }

        [AvaloniaFact]
        public void Show_ABubbleNoiseInASelectedTexture_FindsItsListForThePresetSelector()
        {
            var panel = Show(typeof(BubbleNoise));

            var selector = panel.GetVisualDescendants().OfType<SelectorPreset>().Single();

            Assert.True(selector.IsVisible);
            Assert.NotNull(selector.ShaderPreset);
        }

        [AvaloniaFact]
        public void Show_ACheckerBoard_ShowsOneTransform()
        {
            var panel = Show(typeof(CheckerBoard));
            TransformOf(panel).IsExpanded = true;
            Dispatcher.UIThread.RunJobs();

            var transform = Assert.Single(panel.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Transform2D>());

            Assert.True(TransformOf(panel).IsVisualAncestorOf(transform));
        }
    }
}
