// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Number;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Editors;

public class UserControlLimitedModulatableTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private TView Show<TView>() where TView : Control, new()
    {
        var view = new TView();
        var window = windows.Add(new Window { Content = view, Width = 400, Height = 100 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return view;
    }

    private static TInner Inner<TInner>(Control view) where TInner : Control =>
        view.GetVisualDescendants().OfType<TInner>().First();

    [AvaloniaFact]
    public void Limits_NotSet_KeepTheDefaultsOfEachEditor()
    {
        var dragValue = Show<DragValueModulatable>();
        var integerValue = Show<DragValueIntegerModulatable>();
        var slider = Show<SliderModulatable>();

        Assert.Equal(-10000.0, dragValue.Minimum);
        Assert.Equal(10000.0, dragValue.Maximum);
        Assert.Equal(-10000.0, Inner<DragValue>(dragValue).Minimum);
        Assert.Equal(10000.0, Inner<DragValue>(dragValue).Maximum);
        Assert.Equal(1.0, integerValue.Minimum);
        Assert.Equal(10000.0, integerValue.Maximum);
        Assert.Equal(1.0, Inner<DragValue>(integerValue).Minimum);
        Assert.Equal(10000.0, Inner<DragValue>(integerValue).Maximum);
        Assert.Equal(0.0, slider.Minimum);
        Assert.Equal(1.0, slider.Maximum);
        Assert.Equal(0.0, Inner<SliderCMiX>(slider).Minimum);
        Assert.Equal(1.0, Inner<SliderCMiX>(slider).Maximum);
    }

    [AvaloniaFact]
    public void Limits_OfAVector2_ReachTheDragValuesOfXAndY()
    {
        var filter = (Kaleidoscope)TestServiceProviderFactory.Create()
            .GetRequiredService<ControlFactory>().Create(typeof(Kaleidoscope));
        var vector = Show<VectorModulatable>();

        vector.DataContext = filter.Center;
        vector.Minimum = 0;
        vector.Maximum = 5;
        Dispatcher.UIThread.RunJobs();

        var dragValues = vector.GetVisualDescendants().OfType<DragValueModulatable>().ToList();
        Assert.Equal(2, dragValues.Count);
        Assert.All(dragValues, dragValue => Assert.Equal(0.0, dragValue.Minimum));
        Assert.All(dragValues, dragValue => Assert.Equal(5.0, dragValue.Maximum));
    }
}
