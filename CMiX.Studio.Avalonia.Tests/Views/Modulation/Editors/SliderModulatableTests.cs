// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Number;
using CMiX.UI.Values;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Editors;

public class SliderModulatableTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Title_OfASliderModulatable_ReachesTheSlider()
    {
        var modifier = (TransformSRTModifier)TestServiceProviderFactory.Create()
            .GetRequiredService<ControlFactory>().Create(typeof(TransformSRTModifier));
        var view = new SliderModulatable { Caption = "X", DataContext = modifier.Translate.X };
        ControlTitle.SetText(view, "Position X");
        windows.Add(new Window { Content = view, Width = 400, Height = 100 }).Show();
        Dispatcher.UIThread.RunJobs();

        var slider = view.GetVisualDescendants().OfType<SliderCMiX>().Single();

        Assert.Equal("Position X", ControlTitle.GetText(slider));
    }
}
