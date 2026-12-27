// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Compositing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Views.Compositing;

public class TabLayerPostFXTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void LocalReflection_InTheEffectsOfALayer_IsVisible()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var view = new TabLayerPostFX { DataContext = factory.Create(typeof(Layer)) };
        windows.Add(new Window { Content = view, Width = 500, Height = 1600 }).Show();
        Dispatcher.UIThread.RunJobs();

        var card = view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.LocalReflection>().Single();

        Assert.True(card.IsEffectivelyVisible);
        Assert.True(card.Bounds.Height > 0);
    }
}
