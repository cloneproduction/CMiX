using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Number;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Filters
{
    // The right-click menu of a filter value must reset it to its default.
    public class FilterValueResetTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        [AvaloniaFact]
        public void Reset_TheMenuOfADragValue_RestoresTheDefault()
        {
            var provider = TestServiceProviderFactory.Create();
            var grading = (ColorGrading)provider.GetRequiredService<ControlFactory>().Create(typeof(ColorGrading));
            var view = new CMiX.Studio.Avalonia.Views.ColorGrading { DataContext = grading };
            var window = windows.Add(new Window { Content = view, Width = 500, Height = 800 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            grading.Exposure.Value = 0.3f;
            var value = view.GetVisualDescendants().OfType<DragValue>().Single(c => c.DataContext == grading.Exposure);
            var reset = value.ContextMenu!.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Reset"));

            Assert.NotNull(reset.Command);
            reset.Command.Execute(null);

            Assert.Equal(0.0f, grading.Exposure.Value);
        }
    }
}
