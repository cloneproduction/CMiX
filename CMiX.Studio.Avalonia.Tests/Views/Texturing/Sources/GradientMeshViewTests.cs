using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Choices;
using CMiX.Shaders;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Sources
{
    // GradientMesh view: the time and twist rows, the interpolation, four colors and the resolution.
    public class GradientMeshViewTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private (GradientMesh Source, CMiX.Studio.Avalonia.Views.GradientMesh View) Show()
        {
            var provider = TestServiceProviderFactory.Create();
            var source = (GradientMesh)provider.GetRequiredService<ControlFactory>().Create(typeof(GradientMesh));

            var view = new CMiX.Studio.Avalonia.Views.GradientMesh { DataContext = source };
            var window = windows.Add(new Window { Content = view, Width = 500, Height = 900 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return (source, view);
        }

        private static DragValue TimeRow(CMiX.Studio.Avalonia.Views.GradientMesh view, GradientMesh source) =>
            view.GetVisualDescendants().OfType<DragValue>().Single(d => d.DataContext == source.Time);

        [AvaloniaFact]
        public void Show_TimeRow_HasAModulatorAssignButtonAtItsRight()
        {
            var (source, view) = Show();
            var time = TimeRow(view, source);
            var mainBorder = time.GetVisualDescendants().OfType<Border>().First(b => b.Name == "mainBorder");

            var assign = time.GetVisualDescendants().OfType<ButtonModulatorAssign>().Single();

            Assert.Same(source.ModulatorManager, assign.ModulatorManager);
            var borderContent = time.GetVisualDescendants().OfType<Border>().First(b => b.Name == "borderContent");
            Assert.Contains(mainBorder, borderContent.GetVisualDescendants());
            Assert.Same(borderContent.GetVisualParent(), assign.GetVisualParent()!.GetVisualParent()!.GetVisualParent());
            double Left(Control c) => c.TranslatePoint(new Point(0, 0), view)!.Value.X;
            Assert.True(Left(assign) >= Left(mainBorder) + mainBorder.Bounds.Width - 1);
        }

        [AvaloniaFact]
        public void Bind_TimeRow_IsReadOnlyWhileAModulatorIsBound()
        {
            var (source, view) = Show();
            var time = TimeRow(view, source);
            Assert.False(time.IsReadOnly);

            source.ModulatorManager.AddItem(typeof(RandomModulator));
            var modulator = (RandomModulator)source.ModulatorManager.ManagerData.Items[0];
            source.Time.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs[0]));
            TestServiceProviderFactory.Pump();

            Assert.True(time.IsReadOnly);
        }

        [AvaloniaFact]
        public void Show_View_HasFourSelectorColorsAndTheResolution()
        {
            var (source, view) = Show();

            var colors = view.GetVisualDescendants().OfType<SelectorColor>().ToList();

            Assert.Equal(4, colors.Count);
            Assert.Equal(new object[] { source.ColorA, source.ColorB, source.ColorC, source.ColorD }, colors.Select(c => c.DataContext));
            source.ResolutionIsExpanded = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Single(view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Texturing.TextureResolution>());
        }

        [AvaloniaFact]
        public void Show_InterpolationList_ListsPerceptualAndSpectral()
        {
            var (_, view) = Show();

            var list = view.GetVisualDescendants().OfType<ListBoxCaptioned>().Single(c => c.Caption == "Interpolation");

            Assert.Equal(new object[] { GradientMeshInterpolation.Perceptual, GradientMeshInterpolation.Spectral }, list.ItemsSource!.Cast<object>());
            Assert.Equal(GradientMeshInterpolation.Perceptual, list.SelectedItem);
        }
    }
}
