// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Number;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ViewWave = CMiX.Studio.Avalonia.Views.Wave;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Filters;

// The value rows of the Wave filter.
public class WaveViewTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Show_TheOctaves_LimitsTheDragValueToTheEightOctavesOfTheShader()
    {
        var wave = (Wave)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Wave));
        var view = new ViewWave { DataContext = wave };
        var window = windows.Add(new Window { Content = view, Width = 500, Height = 900 });
        window.Show();
        window.Settle();

        var octaves = view.GetVisualDescendants().OfType<DragValue>().Single(value => value.DataContext == wave.Octaves);

        Assert.Equal("Octaves", octaves.Caption);
        Assert.Equal(8, octaves.Maximum);
    }
}
