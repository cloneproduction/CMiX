using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Texturing;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Controls.Vectors;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing
{
    // The Use Composition Resolution toggle and the Resolution that a texture source that draws shows.
    public class TextureResolutionTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        [AvaloniaFact]
        public void Toggle_UseCompositionResolution_DisablesTheResolution()
        {
            var textureResolution = ((CMiX.Core.Texturing.Sources.TypeWriter)TestServiceProviderFactory.Create()
                .GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Texturing.Sources.TypeWriter))).TextureResolution;
            var view = new TextureResolution { DataContext = textureResolution };
            var window = windows.Add(new Window { Content = view, Width = 500, Height = 300 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var toggle = view.GetVisualDescendants().OfType<ToggleButtonCMiX>().Single();
            var resolution = view.GetVisualDescendants().OfType<EditorInteger2>().Single();
            Assert.False(textureResolution.UseCompositionResolution.Value);
            Assert.True(resolution.IsEffectivelyEnabled);

            PointerInput.Click(window, toggle, MouseButton.Left);
            TestServiceProviderFactory.Pump();

            Assert.True(textureResolution.UseCompositionResolution.Value);
            Assert.False(resolution.IsEffectivelyEnabled);
        }
    }
}
