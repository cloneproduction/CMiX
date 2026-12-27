// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.UI.Controls.Number;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// The sliders of these views go from 0 to 1. The views do not write the limits.
public class SliderRangeTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private List<SliderCMiX> SlidersOf(Type viewType, Type modelType)
    {
        var view = (Control)Activator.CreateInstance(viewType)!;
        view.DataContext = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(modelType);
        windows.Add(new Window { Content = view, Width = 500, Height = 3000 }).Show();
        Dispatcher.UIThread.RunJobs();
        return view.GetVisualDescendants().OfType<SliderCMiX>().ToList();
    }

    [AvaloniaTheory]
    [InlineData(typeof(CMiX.Studio.Avalonia.Views.Material), typeof(CMiX.Core.Materials.Material), 4)]
    [InlineData(typeof(CMiX.Studio.Avalonia.Views.Mesh), typeof(CMiX.Core.Mesh), 1)]
    [InlineData(typeof(SettingsComposableCompositing), typeof(CMiX.Core.Compositing.Layer), 1)]
    [InlineData(typeof(CMiX.Studio.Avalonia.Views.AlphaModifier), typeof(CMiX.Core.Modulation.Modifiers.AlphaModifier), 1)]
    [InlineData(typeof(CMiX.Studio.Avalonia.Views.RenderRandomEntityModifier), typeof(CMiX.Core.Modulation.Modifiers.RenderRandomEntityModifier), 1)]
    [InlineData(typeof(CMiX.Studio.Avalonia.Views.RenderSequenceEntityModifier), typeof(CMiX.Core.Modulation.Modifiers.RenderSequenceEntityModifier), 1)]
    public void Show_AViewWithSliders_EverySliderGoesFromZeroToOne(Type viewType, Type modelType, int count)
    {
        var sliders = SlidersOf(viewType, modelType);

        Assert.Equal(count, sliders.Count);
        Assert.All(sliders, slider =>
        {
            Assert.Equal(0, slider.Minimum);
            Assert.Equal(1, slider.Maximum);
        });
    }

    [AvaloniaFact]
    public void Show_TheCompositingSettings_TheAlphaSliderHasTheHeightOfAControl()
    {
        var slider = Assert.Single(SlidersOf(typeof(SettingsComposableCompositing), typeof(CMiX.Core.Compositing.Layer)));

        Assert.Equal((double)Application.Current!.FindResource("ControlHeightMD")!, slider.Bounds.Height);
    }
}
