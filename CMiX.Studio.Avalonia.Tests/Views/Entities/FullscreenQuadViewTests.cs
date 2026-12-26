using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Entities;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Entities;

// The engine applies the transform of the diffuse texture, so the Transform section of its texture shows that one.
public class FullscreenQuadViewTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private (FullscreenQuad Quad, ExpanderIndented Expander) ShowTransformTexture()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var quad = (FullscreenQuad)factory.Create(typeof(FullscreenQuad));
        var view = new CMiX.Studio.Avalonia.Views.FullscreenQuad { DataContext = quad };
        windows.Add(new Window { Content = new ScrollViewer { Content = view }, Width = 400, Height = 1200 }).Show();
        Dispatcher.UIThread.RunJobs();

        var section = view.GetVisualDescendants().OfType<SectionEntityTexture>().Single();
        var expander = section.GetVisualDescendants().OfType<ExpanderIndented>()
            .Single(expander => Equals(expander.Header, "Transform") && !expander.GetVisualAncestors().OfType<ExpanderIndented>().Any());
        expander.IsExpanded = true;
        Dispatcher.UIThread.RunJobs();
        return (quad, expander);
    }

    [AvaloniaFact]
    public void Show_TheTransformTexturePanel_HasTheTransformOfTheDiffuseTexture()
    {
        var (quad, expander) = ShowTransformTexture();

        var transform = expander.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Transform2D>().Single();

        Assert.Same(quad.Texture.DiffuseTexture.Transform2D, transform.DataContext);
    }

    [AvaloniaFact]
    public void Show_TheTransformTexturePanel_HasTheSamplerStateOfTheDiffuseTexture()
    {
        var (quad, expander) = ShowTransformTexture();

        var sampler = expander.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.SamplerState>().Single();

        Assert.Same(quad.Texture.DiffuseTexture.SamplerState, sampler.DataContext);
    }
}
