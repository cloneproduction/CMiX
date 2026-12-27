// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Views.Rendering;

public class AmbientOcclusionTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void IsExpanded_CloseAndOpenTheSection_WritesTheStateToTheAmbientOcclusion()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var ambientOcclusion = ((Layer)factory.Create(typeof(Layer))).AmbientOcclusion;
        var view = new CMiX.Studio.Avalonia.Views.AmbientOcclusion { DataContext = ambientOcclusion };
        windows.Add(new Window { Content = view, Width = 400, Height = 800 }).Show();
        Dispatcher.UIThread.RunJobs();
        var section = view.GetVisualDescendants().OfType<ExpanderIndented>().Single();
        Assert.True(section.IsExpanded);

        section.IsExpanded = false;
        Assert.False(ambientOcclusion.IsExpanded);

        section.IsExpanded = true;
        Assert.True(ambientOcclusion.IsExpanded);
    }
}
