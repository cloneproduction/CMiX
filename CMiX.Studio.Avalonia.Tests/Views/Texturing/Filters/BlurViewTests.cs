// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ViewBlur = CMiX.Studio.Avalonia.Views.Blur;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Filters;

// The value rows of the Blur filter.
public class BlurViewTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Show_WithTheReduceSectionOpen_NamesEachRowWithTheLabelOfItsValue()
    {
        var blur = (Blur)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ReduceIsExpanded = true;
        var view = new ViewBlur { DataContext = blur };
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 700 });
        window.Show();
        window.Settle();

        Assert.Equal(["Amount", "Radius", "Mip", "Samples", "Reduce", "Softness"], ModulatableCaptions.Of(view));
    }
}
